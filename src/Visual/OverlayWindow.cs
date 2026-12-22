using System;
using System.Drawing.Imaging;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AMS2Overlay
{
    /// <summary>Janela sem borda, sempre no topo, com transparência por pixel. Travada: cliques passam para o jogo.</summary>
    public sealed class OverlayWindow : Form
    {
        public readonly Painter P;
        readonly Config cfg;
        bool locked = true;
        bool moved;

        const int WS_EX_LAYERED = 0x80000, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x8000000, WS_EX_TOPMOST = 0x8;
        const int GWL_EXSTYLE = -20;
        const int WM_NCHITTEST = 0x84, HTCAPTION = 2, WM_EXITSIZEMOVE = 0x232, WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;

        [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; public PT(int x, int y) { this.x = x; this.y = y; } }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int cx, cy; public SZ(int a, int b) { cx = a; cy = b; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alpha, fmt; }

        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT srcPos, int key, ref BLEND b, int flags);

        public OverlayWindow(Painter p, Config cfg)
        {
            P = p; this.cfg = cfg;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "AMS2 Overlay - " + p.Title;
            TopMost = true;
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            int x = cfg.GetI(p.Key, "x", (int)(scr.Left + scr.Width * p.DefX));
            int y = cfg.GetI(p.Key, "y", (int)(scr.Top + scr.Height * p.DefY));
            Location = new Point(x, y);
            Size = new Size(10, 10);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
                if (locked) cp.ExStyle |= WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public bool Locked
        {
            get { return locked; }
            set
            {
                if (locked == value) return;
                locked = value;
                if (!IsHandleCreated) return;
                int ex = GetWindowLong(Handle, GWL_EXSTYLE);
                ex = locked ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT);
                SetWindowLong(Handle, GWL_EXSTYLE, ex);
            }
        }

        /// <summary>
        /// Escala base pela resolução do monitor onde o widget está (desenhados para 1080p): Full HD = 1, QHD (1440p) = 1,33,
        /// 4K (2160p) = 2. Assim o widget ocupa a mesma fração da tela em qualquer monitor.
        /// </summary>
        public static float BaseFor(Screen s) { return Math.Max(0.6f, Math.Min(3f, s.Bounds.Height / 1080f)); }

        float monBase = -1; // escala do monitor atual (recalcula quando a janela muda de lugar)

        /// <summary>Escala base: "auto" (pelo monitor) ou um número fixo em geral.escala_base.</summary>
        public float BaseScale(Ctx c)
        {
            float v;
            string s = c.Cfg.Get("geral", "escala_base", "auto");
            if (float.TryParse(s.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v > 0.3f) return v;
            if (monBase < 0) monBase = BaseFor(Screen.FromPoint(new Point(Left + 20, Top + 20)));
            return monBase;
        }

        public float Scale(Ctx c)
        {
            return Math.Max(0.4f, BaseScale(c) * c.Cfg.GetF("geral", "escala", 1f) * c.Cfg.GetF(P.Key, "escala", 1f));
        }

        /// <summary>Pede redesenho já no próximo quadro (ex.: enquanto o tamanho é ajustado com o mouse).</summary>
        public bool Dirty;

        /// <summary>Desenha o widget num bitmap ARGB (usado pela janela e pelo modo --snapshot).</summary>
        public const float STRIP = 18; // faixa com o nome do widget, só no modo edição (acima do conteúdo)

        public static Bitmap Draw(Painter p, Ctx c, float scale)
        {
            SizeF s = p.Measure(c);
            float top = c.Locked ? 0 : STRIP;
            int w = Math.Max(1, (int)Math.Ceiling(s.Width * scale)), h = Math.Max(1, (int)Math.Ceiling((s.Height + top) * scale));
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Theme.Prepare(g);
                g.Clear(Color.Transparent);
                DrawContent(g, p, c, s, top, scale);
            }
            return bmp;
        }

        /// <summary>Desenha faixa de edição + conteúdo do widget numa superfície já limpa.</summary>
        public static void DrawContent(Graphics g, Painter p, Ctx c, SizeF s, float top, float scale)
        {
            Theme.BeginFrame(scale, 0);
            g.ScaleTransform(scale, scale);
            if (!c.Locked)
            {
                // faixa de edição: nome e tamanho atual (o que o usuário escolheu: geral x widget)
                int pct = (int)Math.Round(c.Cfg.GetF("geral", "escala", 1f) * c.Cfg.GetF(p.Key, "escala", p.DefScale) * 100);
                float sw = Math.Min(s.Width, 200);
                Theme.Round(g, Theme.Accent, 0, 0, sw, STRIP - 2, 3);
                Theme.Txt(g, p.Title + "  " + pct + "%", Theme.SB(12), Color.Black, 5, 0, sw - 8, STRIP - 2, -1);
                g.TranslateTransform(0, top);
                Theme.BeginFrame(scale, top);
            }
            try { p.Paint(g, c); }
            catch (Exception ex) { Theme.Txt(g, "erro: " + ex.Message, Theme.S(11), Theme.Red, 0, 0, s.Width, 20, -1); }
            if (!c.Locked)
            {
                using (Pen pen = new Pen(Theme.Accent, 2f / scale) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
                    g.DrawRectangle(pen, 1, 1, s.Width - 2, s.Height - 2);
                // alça de tamanho no canto inferior direito (arrastar) — a roda do mouse também muda o tamanho
                float gx = s.Width - GRIP, gy = s.Height - GRIP;
                Theme.Round(g, Theme.Accent, gx, gy, GRIP, GRIP, 3);
                using (Pen pen = new Pen(Color.Black, 1.6f))
                    for (int k = 1; k <= 3; k++) g.DrawLine(pen, gx + GRIP - k * 4 - 1, gy + GRIP - 2, gx + GRIP - 2, gy + GRIP - k * 4 - 1);
                // marcas nas bordas que mudam só a largura (direita) ou só a altura (embaixo)
                if (p.CanWiden) Theme.Round(g, Theme.Accent, s.Width - 5, s.Height * 0.35f, 4, Math.Max(12, s.Height * 0.3f), 2);
                if (p.CanHeighten) Theme.Round(g, Theme.Accent, s.Width * 0.35f, s.Height - 5, Math.Max(12, s.Width * 0.3f), 4, 2);
            }
        }

        /// <summary>Lado da alça de tamanho (px na escala 1).</summary>
        public const float GRIP = 16;

        int strip; // pixels da faixa atualmente aplicada (janela fica "strip" px acima do conteúdo)
        double lastRender = -1;
        bool lastLocked;
        public int ContentTop { get { return Top + strip; } }
        public void PlaceContent(int x, int y) { Location = new Point(x, y - strip); }

        /// <summary>Respeita a taxa máxima do widget (widgets lentos não precisam de 30 fps).</summary>
        public bool Due(Ctx c)
        {
            if (Dirty || lastRender < 0 || c.Locked != lastLocked || P.Hz <= 0) return true;
            return c.Time - lastRender >= 1.0 / P.Hz - 0.005;
        }

        readonly FrameSurface surface = new FrameSurface();
        byte lastAlpha;
        int lastW, lastH, lastX = int.MinValue, lastY = int.MinValue;
        /// <summary>Quadros desenhados e quadros realmente enviados à tela (para diagnóstico).</summary>
        public int Drawn, Sent, Failed;

        public void Render(Ctx c)
        {
            if (!IsHandleCreated) return;
            lastRender = c.Time; lastLocked = c.Locked; Dirty = false;
            float sc = Scale(c);
            lastScale = sc;
            int want = c.Locked ? 0 : (int)Math.Ceiling(STRIP * sc);
            if (want != strip) { Location = new Point(Left, Top + strip - want); strip = want; }
            bool changed = surface.Render(P, c, sc);
            Drawn++;
            byte alpha = (byte)Math.Max(40, Math.Min(255, (int)(255 * c.Cfg.GetF("geral", "opacidade", 1f))));
            // Imagem igual, mesma opacidade, mesmo tamanho e lugar: nada a enviar ao compositor.
            if (!changed && alpha == lastAlpha && surface.Width == lastW && surface.Height == lastH && Left == lastX && Top == lastY) return;
            PT pos = new PT(Left, Top), src = new PT(0, 0);
            SZ size = new SZ(surface.Width, surface.Height);
            BLEND bl = new BLEND();
            bl.op = 0; bl.flags = 0; bl.fmt = 1; bl.alpha = alpha;
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, surface.Hdc, ref src, 0, ref bl, 2))
            {
                Failed++;
                surface.Invalidate(); // tenta enviar de novo no próximo quadro
                return;
            }
            Sent++;
            lastAlpha = alpha; lastW = surface.Width; lastH = surface.Height; lastX = Left; lastY = Top;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) surface.Dispose();
            base.Dispose(disposing);
        }

        public void KeepOnTop()
        {
            if (IsHandleCreated && Visible) SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        // ---- tamanho pelo mouse (destravado): arrastar a alça do canto ou girar a roda sobre o widget
        bool resizing;
        /// <summary>O que o arrasto muda: 0 = tamanho (canto), 1 = largura (borda direita), 2 = altura ou linhas (borda de baixo).</summary>
        int resizeMode;
        Point resizeStart;
        float resizeScale0, resizeW0, resizeH0;
        int resizeV0;
        float lastScale = 1;

        bool InGrip(Point screenPt)
        {
            int g = (int)Math.Ceiling(GRIP * lastScale) + 4;
            return screenPt.X >= Right - g && screenPt.Y >= Bottom - g;
        }

        const int EDGE = 8; // px da borda que pegam o arrasto de largura ou altura
        bool InRightEdge(Point p) { return P.CanWiden && !InGrip(p) && p.X >= Right - EDGE && p.Y >= Top + strip; }
        bool InBottomEdge(Point p) { return P.CanHeighten && !InGrip(p) && p.Y >= Bottom - EDGE; }

        int Rows() { return cfg.GetI(P.Key, P.RowsKey, P.RowsDefault); }

        /// <summary>Largura (1) ou altura/linhas (2) a partir do fator do arrasto, em passos de 5% (ou de uma linha).</summary>
        void SetStretch(int mode, float f)
        {
            if (mode == 2 && P.RowsKey != null)
            {
                int rows = Math.Max(P.RowsMin, Math.Min(P.RowsMax, (int)Math.Round(resizeV0 * f)));
                if (rows == Rows()) return;
                cfg.Set(P.Key, P.RowsKey, rows); Dirty = true; return;
            }
            string key = mode == 1 ? "largura" : "altura";
            int v = (int)Math.Round(Math.Max(Painter.MinStretch, Math.Min(Painter.MaxStretch, resizeV0 * f)) / 5f) * 5;
            if (v == cfg.GetI(P.Key, key, 100)) return;
            cfg.Set(P.Key, key, v); Dirty = true;
        }

        /// <summary>Muda o tamanho só deste widget (escala do widget), entre 40% e 300%.</summary>
        void SetWidgetScale(float v)
        {
            v = (float)Math.Round(Math.Max(0.4f, Math.Min(3f, v)) * 20) / 20f; // passos de 5%
            if (Math.Abs(v - cfg.GetF(P.Key, "escala", P.DefScale)) < 0.001f) return;
            cfg.Set(P.Key, "escala", v);
            Dirty = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (locked || e.Button != MouseButtons.Left) return;
            Point pt = Cursor.Position;
            resizeMode = InRightEdge(pt) ? 1 : (InBottomEdge(pt) ? 2 : 0);
            resizeV0 = resizeMode == 1 ? cfg.GetI(P.Key, "largura", P.DefWidth) : (resizeMode == 2 ? (P.RowsKey != null ? Rows() : cfg.GetI(P.Key, "altura", P.DefHeight)) : 0);
            resizing = true; Capture = true;
            resizeStart = pt; resizeScale0 = cfg.GetF(P.Key, "escala", P.DefScale);
            resizeW0 = Math.Max(20, Width); resizeH0 = Math.Max(20, Height - strip);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!resizing)
            {
                Point q = Cursor.Position;
                Cursor = locked ? Cursors.Default : (InGrip(q) ? Cursors.SizeNWSE : (InRightEdge(q) ? Cursors.SizeWE : (InBottomEdge(q) ? Cursors.SizeNS : Cursors.SizeAll)));
                return;
            }
            Point p = Cursor.Position;
            if (resizeMode == 1) { SetStretch(1, (resizeW0 + p.X - resizeStart.X) / resizeW0); return; }
            if (resizeMode == 2) { SetStretch(2, (resizeH0 + p.Y - resizeStart.Y) / resizeH0); return; }
            float f = Math.Max((resizeW0 + p.X - resizeStart.X) / resizeW0, (resizeH0 + p.Y - resizeStart.Y) / resizeH0);
            SetWidgetScale(resizeScale0 * f);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!resizing) return;
            resizing = false; Capture = false;
            cfg.Save();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
            if (m.Msg == WM_NCHITTEST && !locked)
            {
                // alça: área "cliente" (recebe o arrasto de tamanho); o resto: arrastar move a janela
                Point pt = new Point((short)(m.LParam.ToInt64() & 0xFFFF), (short)((m.LParam.ToInt64() >> 16) & 0xFFFF));
                m.Result = (IntPtr)(resizing || InGrip(pt) || InRightEdge(pt) || InBottomEdge(pt) ? 1 : HTCAPTION); // 1 = HTCLIENT
                return;
            }
            if (m.Msg == 0x20A && !locked) // roda do mouse: +-5% por clique
            {
                int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
                SetWidgetScale(cfg.GetF(P.Key, "escala", P.DefScale) + (delta > 0 ? 0.05f : -0.05f));
                cfg.Save();
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == WM_EXITSIZEMOVE && moved) SavePos();
        }

        protected override void OnMove(EventArgs e) { base.OnMove(e); moved = true; monBase = -1; }

        public void SavePos()
        {
            moved = false;
            cfg.Set(P.Key, "x", Left);
            cfg.Set(P.Key, "y", ContentTop);
            cfg.Save();
        }
    }
}
