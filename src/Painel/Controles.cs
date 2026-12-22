using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Windows.Forms;

namespace AMS2Overlay
{
    /// <summary>Peças do visual 2.0 do launcher: cores, ícones e controles desenhados (cartão, chave, botão, lista).</summary>
    static class Lz
    {
        public static readonly Color Bg = Color.FromArgb(17, 19, 23), Side = Color.FromArgb(22, 25, 30), Card = Color.FromArgb(27, 31, 38);
        public static readonly Color Line = Color.FromArgb(38, 43, 51), Line2 = Color.FromArgb(52, 59, 70), Chip = Color.FromArgb(38, 44, 53), Hover = Color.FromArgb(31, 37, 46);
        public static readonly Color Fg = Color.FromArgb(232, 235, 239), Dim = Color.FromArgb(151, 160, 172), Faint = Color.FromArgb(125, 135, 147);
        public static readonly Color Acc = Color.FromArgb(28, 166, 255), Ink = Color.FromArgb(4, 18, 29), Off = Color.FromArgb(53, 60, 71);
        /// <summary>Escala do painel pelo monitor (1 no Full HD, 1,33 no QHD, 2 no 4K). Medidas desenhadas e fontes multiplicam por ela.</summary>
        public static float K = 1;
        public static Font Body, Bold, Small, Cap, Key, Title, Big;
        static Lz() { SetScale(1); }
        /// <summary>Define a escala e recria as fontes. Chamar antes de montar o painel.</summary>
        public static void SetScale(float k)
        {
            K = k;
            Body = new Font("Segoe UI", 10.5f * k); Bold = new Font("Segoe UI", 10.5f * k, FontStyle.Bold); Small = new Font("Segoe UI", 10.5f * k);
            Cap = new Font("Segoe UI", 9.5f * k, FontStyle.Bold); Key = new Font("Segoe UI", 10f * k);
            Title = new Font("Segoe UI", 17f * k, FontStyle.Bold); Big = new Font("Segoe UI", 13f * k, FontStyle.Bold);
        }
        /// <summary>Medida lógica (como no Full HD) em pixels.</summary>
        public static int S(float v) { return (int)Math.Round(v * K); }

        /// <summary>Escala para um monitor: altura / 1080 (mínimo 1), limitada para a janela de 980 x 640 lógicos caber na área útil.</summary>
        /// <summary>Teste: escala fixa (simula Full HD, QHD ou 4K). 0 = pelo monitor.</summary>
        public static float Forced;

        public static float ScaleFor(Screen s)
        {
            if (Forced > 0) return Forced;
            Rectangle wa = s.WorkingArea;
            float k = Math.Max(1f, s.Bounds.Height / 1080f);
            return Math.Max(1f, Math.Min(k, Math.Min((wa.Height - 50) / 640f, (wa.Width - 30) / 980f)));
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Cor de fundo real atrás de um controle (o cartão arredondado pinta um preenchimento diferente do BackColor).</summary>
        public static Color Back(Control c)
        {
            Control p = c.Parent;
            RoundPanel rp = p as RoundPanel;
            if (rp != null) return rp.Fill;
            return p != null ? p.BackColor : Bg;
        }

        public static void FillRound(Graphics g, Color c, RectangleF r, float rad)
        {
            using (GraphicsPath p = Round(r, rad)) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, Color c, RectangleF r, float rad, float w)
        {
            using (GraphicsPath p = Round(r, rad)) using (Pen pen = new Pen(c, w)) g.DrawPath(pen, p);
        }

        /// <summary>Ícones do menu, traço de 1,6 px numa caixa de 18 px.</summary>
        public static void Icon(Graphics g, string name, float x, float y, Color c)
        {
            GraphicsState gs = g.Save();
            g.TranslateTransform(x, y); g.ScaleTransform(K, K); x = 0; y = 0; // desenhado em 18 px lógicos
            using (Pen p = new Pen(c, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                switch (name)
                {
                    case "inicio":
                        g.DrawLines(p, new[] { new PointF(x + 2, y + 9), new PointF(x + 9, y + 2.5f), new PointF(x + 16, y + 9) });
                        g.DrawLines(p, new[] { new PointF(x + 4, y + 8), new PointF(x + 4, y + 15.5f), new PointF(x + 14, y + 15.5f), new PointF(x + 14, y + 8) });
                        break;
                    case "widgets":
                        for (int i = 0; i < 4; i++) using (GraphicsPath q = Round(new RectangleF(x + 2 + (i % 2) * 8, y + 2 + (i / 2) * 8, 6, 6), 1.5f)) g.DrawPath(p, q);
                        break;
                    case "layout":
                        using (GraphicsPath q = Round(new RectangleF(x + 1.5f, y + 3, 15, 10.5f), 2)) g.DrawPath(p, q);
                        g.DrawLine(p, x + 6, y + 16.5f, x + 12, y + 16.5f);
                        break;
                    case "atalhos":
                        using (GraphicsPath q = Round(new RectangleF(x + 1.5f, y + 4.5f, 15, 9.5f), 2)) g.DrawPath(p, q);
                        g.DrawLine(p, x + 6, y + 11, x + 12, y + 11);
                        g.DrawLine(p, x + 5, y + 7.5f, x + 5.2f, y + 7.5f); g.DrawLine(p, x + 9, y + 7.5f, x + 9.2f, y + 7.5f); g.DrawLine(p, x + 13, y + 7.5f, x + 13.2f, y + 7.5f);
                        break;
                    case "transmissao":
                        g.DrawEllipse(p, x + 7, y + 7, 4, 4);
                        g.DrawArc(p, x + 3.5f, y + 3.5f, 11, 11, 135, 90); g.DrawArc(p, x + 3.5f, y + 3.5f, 11, 11, -45, 90);
                        g.DrawArc(p, x + 0.5f, y + 0.5f, 17, 17, 140, 80); g.DrawArc(p, x + 0.5f, y + 0.5f, 17, 17, -40, 80);
                        break;
                    case "geral":
                        g.DrawEllipse(p, x + 6, y + 6, 6, 6);
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4;
                            g.DrawLine(p, x + 9 + (float)Math.Cos(a) * 5.6f, y + 9 + (float)Math.Sin(a) * 5.6f, x + 9 + (float)Math.Cos(a) * 7.6f, y + 9 + (float)Math.Sin(a) * 7.6f);
                        }
                        break;
                    case "sair":
                        g.DrawArc(p, x + 3, y + 4, 12, 12, -60, 300);
                        g.DrawLine(p, x + 9, y + 2, x + 9, y + 9);
                        break;
                }
            }
            g.Restore(gs);
        }
    }

    /// <summary>Cartão arredondado com borda fina. BackColor é a cor de trás (cantos); Fill, a do cartão.</summary>
    class RoundPanel : Panel
    {
        public Color Fill = Lz.Card, Border = Lz.Line;
        public int Radius = 10;
        public RoundPanel() { DoubleBuffered = true; BackColor = Lz.Bg; ResizeRedraw = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Lz.FillRound(e.Graphics, Fill, r, Radius * Lz.K);
            if (Border.A > 0) Lz.StrokeRound(e.Graphics, Border, r, Radius * Lz.K, 1);
        }
    }

    /// <summary>Chave de liga e desliga (com texto opcional à direita). Continua sendo um CheckBox para o resto do código.</summary>
    sealed class Toggle : CheckBox
    {
        public Toggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand; Font = Lz.Body; ForeColor = Lz.Fg; AutoSize = true;
        }
        public override Size GetPreferredSize(Size proposed)
        {
            int tw = string.IsNullOrEmpty(Text) ? 0 : TextRenderer.MeasureText(Text, Font).Width + Lz.S(8);
            return new Size(Lz.S(36) + tw, Lz.S(26));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            float k = Lz.K;
            RectangleF t = new RectangleF(0.5f, (Height - 20 * k) / 2f, 34 * k, 20 * k);
            Lz.FillRound(g, Checked ? Lz.Acc : Lz.Off, t, 10 * k);
            using (SolidBrush b = new SolidBrush(Enabled ? Color.White : Lz.Faint)) g.FillEllipse(b, Checked ? t.Right - 17 * k : t.X + 3 * k, t.Y + 3 * k, 14 * k, 14 * k);
            if (!string.IsNullOrEmpty(Text))
                TextRenderer.DrawText(g, Text, Font, new Rectangle(Lz.S(42), 0, Width - Lz.S(42), Height), ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Etiqueta de escolha (ex.: "Corrida" em "Aparece em").</summary>
    sealed class ChipToggle : CheckBox
    {
        public ChipToggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand; Font = Lz.Small; AutoSize = true;
        }
        public override Size GetPreferredSize(Size proposed) { return new Size(TextRenderer.MeasureText(Text, Font).Width + Lz.S(22), Lz.S(30)); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            if (Checked) Lz.FillRound(g, Color.FromArgb(36, 28, 166, 255), r, 15 * Lz.K);
            Lz.StrokeRound(g, Checked ? Lz.Acc : Lz.Line2, r, 15 * Lz.K, 1);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Checked ? Color.White : Lz.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Botão arredondado: primário (azul) ou comum (contorno).</summary>
    sealed class PillButton : Button
    {
        public bool Primary;
        bool hover;
        public PillButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand; Font = Lz.Body; FlatStyle = FlatStyle.Flat;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            if (Primary) Lz.FillRound(g, hover ? Color.FromArgb(70, 185, 255) : Lz.Acc, r, 8 * Lz.K);
            else { Lz.FillRound(g, hover ? Lz.Chip : Lz.Back(this), r, 8 * Lz.K); Lz.StrokeRound(g, Lz.Line2, r, 8 * Lz.K, 1); }
            TextRenderer.DrawText(g, Text, Primary ? Lz.Bold : Font, ClientRectangle, Primary ? Lz.Ink : (Enabled ? Lz.Fg : Lz.Faint),
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Item do menu lateral: ícone, texto e marca azul quando selecionado.</summary>
    sealed class NavItem : Button
    {
        public string IconName = "";
        public bool Selected, Danger;
        bool hover;
        public NavItem()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand; Font = Lz.Body; FlatStyle = FlatStyle.Flat;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Side);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            if (Selected || hover) Lz.FillRound(g, Selected ? Lz.Hover : Color.FromArgb(26, 30, 37), r, 8 * Lz.K);
            if (Selected) Lz.FillRound(g, Lz.Acc, new RectangleF(0, 8 * Lz.K, 3 * Lz.K, Height - 16 * Lz.K), 1.5f * Lz.K);
            Color c = Danger ? Color.FromArgb(255, 122, 122) : (Selected ? Color.White : Lz.Dim);
            Lz.Icon(g, IconName, 11 * Lz.K, (Height - 18 * Lz.K) / 2f, c);
            TextRenderer.DrawText(g, Text, Selected ? Lz.Bold : Font, new Rectangle(Lz.S(40), 0, Width - Lz.S(42), Height), c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Opção grande de escolha única (modo piloto / transmissão): título, descrição e o atalho.</summary>
    sealed class OptionCard : Control
    {
        public string Title = "", Sub = "", KeyText = "";
        bool sel, hover;
        public bool Selected { get { return sel; } set { if (sel != value) { sel = value; Invalidate(); } } }
        public OptionCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Lz.FillRound(g, sel ? Color.FromArgb(22, 44, 64) : (hover ? Lz.Card : Lz.Back(this)), r, 9 * Lz.K);
            Lz.StrokeRound(g, sel ? Lz.Acc : Lz.Line2, r, 9 * Lz.K, 1);
            // marcador redondo
            float cy = Height / 2f;
            float k = Lz.K;
            using (Pen p = new Pen(sel ? Lz.Acc : Color.FromArgb(90, 100, 114), (sel ? 5 : 2) * k)) g.DrawEllipse(p, (sel ? 16.5f : 15) * k, cy - (sel ? 5.5f : 7) * k, (sel ? 11 : 14) * k, (sel ? 11 : 14) * k);
            TextRenderer.DrawText(g, Title, Lz.Bold, new Rectangle(Lz.S(42), (int)(cy - 22 * k), Width - Lz.S(52), Lz.S(22)), Lz.Fg, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Sub, Lz.Small, new Rectangle(Lz.S(42), (int)(cy + 1 * k), Width - Lz.S(52), Lz.S(20)), Lz.Dim, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            if (KeyText.Length > 0)
            {
                int kw = TextRenderer.MeasureText(KeyText, Lz.Key).Width + Lz.S(12);
                Lz.FillRound(g, Lz.Chip, new RectangleF(Width - kw - 12 * k, cy - 12 * k, kw, 24 * k), 6 * k);
                TextRenderer.DrawText(g, KeyText, Lz.Key, new Rectangle(Width - kw - Lz.S(12), (int)(cy - 12 * k), kw, Lz.S(24)), Lz.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    /// <summary>Etiqueta com a tecla de atalho de uma ação.</summary>
    sealed class KeyChip : Label
    {
        public KeyChip() { AutoSize = true; Font = Lz.Key; ForeColor = Lz.Dim; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        public override Size GetPreferredSize(Size proposed) { return new Size(TextRenderer.MeasureText(string.IsNullOrEmpty(Text) ? " " : Text, Font).Width + Lz.S(12), Lz.S(24)); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            Lz.FillRound(g, Lz.Chip, new RectangleF(0, 0, Width, Height), 6 * Lz.K);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Bolinha de estado (verde conectado, amarelo aguardando...).</summary>
    sealed class StatusDot : Control
    {
        Color col = Color.Gray;
        public Color Color { get { return col; } set { if (col != value) { col = value; Invalidate(); } } }
        public StatusDot() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            float s = Math.Min(Width, Height);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(40, col))) g.FillEllipse(b, 0.5f, 0.5f, s - 1, s - 1);
            float d = Math.Max(6, s * 0.34f);
            using (SolidBrush b = new SolidBrush(col)) g.FillEllipse(b, (s - d) / 2, (s - d) / 2, d, d);
        }
    }

    /// <summary>Controle deslizante (tamanho do widget).</summary>
    sealed class Slider : Control
    {
        public int Minimum = 40, Maximum = 300, Step = 5;
        int val = 100;
        bool drag;
        public event EventHandler ValueChanged;
        public int Value
        {
            get { return val; }
            set { int v = Math.Max(Minimum, Math.Min(Maximum, value)); if (v != val) { val = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); } }
        }
        public Slider() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); Cursor = Cursors.Hand; Height = 24; }
        void FromMouse(int x)
        {
            float f = Math.Max(0, Math.Min(1, (x - 9f * Lz.K) / Math.Max(1, Width - 18 * Lz.K)));
            Value = (int)Math.Round((Minimum + f * (Maximum - Minimum)) / Step) * Step;
        }
        protected override void OnMouseDown(MouseEventArgs e) { drag = true; FromMouse(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) FromMouse(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { drag = false; base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            float k = Lz.K, f = (val - Minimum) / (float)Math.Max(1, Maximum - Minimum), cy = Height / 2f, w = Width - 18 * k;
            Lz.FillRound(g, Lz.Off, new RectangleF(9 * k, cy - 2 * k, w, 4 * k), 2 * k);
            Lz.FillRound(g, Lz.Acc, new RectangleF(9 * k, cy - 2 * k, Math.Max(4 * k, w * f), 4 * k), 2 * k);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, 9 * k + w * f - 8 * k, cy - 8 * k, 16 * k, 16 * k);
        }
    }

    /// <summary>Lista de widgets por grupo, cada um com a sua chave. Clique na linha seleciona; na chave, liga ou desliga.</summary>
    sealed class WidgetList : Control
    {
        sealed class Item { public string Text, Group; public bool Checked; }
        readonly List<Item> items = new List<Item>();
        int sel = -1, hot = -1;
        static int RH { get { return Lz.S(26); } }
        static int GH { get { return Lz.S(26); } }
        static int PAD { get { return Lz.S(8); } }
        public event EventHandler SelectedIndexChanged;
        public event Action<int, bool> ItemToggled;

        public WidgetList() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); Cursor = Cursors.Hand; }

        public void Add(string text, string group) { items.Add(new Item { Text = text, Group = group }); Invalidate(); }
        public void SetItemChecked(int i, bool v) { if (i >= 0 && i < items.Count && items[i].Checked != v) { items[i].Checked = v; Invalidate(); } }
        public int SelectedIndex
        {
            get { return sel; }
            set { if (value == sel || value < -1 || value >= items.Count) return; sel = value; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); }
        }

        /// <summary>y de cada linha (com os títulos de grupo intercalados).</summary>
        int RowY(int index)
        {
            int y = PAD; string g = null;
            for (int i = 0; i <= index && i < items.Count; i++)
            {
                if (items[i].Group != g) { g = items[i].Group; y += (i == 0 ? 0 : PAD) + GH; }
                if (i < index) y += RH;
            }
            return y;
        }

        int Hit(int my)
        {
            for (int i = 0; i < items.Count; i++) { int y = RowY(i); if (my >= y && my < y + RH) return i; }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Y); if (h != hot) { hot = h; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = Hit(e.Y);
            if (i >= 0)
            {
                if (e.X >= Width - PAD - Lz.S(40)) { items[i].Checked = !items[i].Checked; Invalidate(); if (ItemToggled != null) ItemToggled(i, items[i].Checked); }
                SelectedIndex = i;
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            float k = Lz.K;
            Lz.FillRound(g, Lz.Card, r, 10 * k);
            Lz.StrokeRound(g, Lz.Line, r, 10 * k, 1);
            string grp = null;
            for (int i = 0; i < items.Count; i++)
            {
                int y = RowY(i);
                if (items[i].Group != grp)
                {
                    grp = items[i].Group;
                    TextRenderer.DrawText(g, grp.ToUpperInvariant(), Lz.Cap, new Rectangle(PAD + Lz.S(8), y - GH + Lz.S(4), Width - Lz.S(30), GH - Lz.S(6)), Lz.Faint, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                bool on = i == sel;
                if (on || i == hot) Lz.FillRound(g, on ? Color.FromArgb(38, 45, 56) : Color.FromArgb(32, 37, 45), new RectangleF(PAD, y, Width - PAD * 2, RH), 6 * k);
                TextRenderer.DrawText(g, items[i].Text, on ? Lz.Bold : Lz.Small, new Rectangle(PAD + Lz.S(8), y, Width - Lz.S(70), RH), on ? Color.White : (items[i].Checked ? Lz.Fg : Lz.Faint),
                                      TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                RectangleF t = new RectangleF(Width - PAD - 36 * k, y + (RH - 16 * k) / 2f, 28 * k, 16 * k);
                Lz.FillRound(g, items[i].Checked ? Lz.Acc : Lz.Off, t, 8 * k);
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, items[i].Checked ? t.Right - 14 * k : t.X + 2 * k, t.Y + 2 * k, 12 * k, 12 * k);
            }
        }
    }

    /// <summary>Prévia do widget selecionado, sobre um fundo que lembra a pista.</summary>
    sealed class WidgetPreview : Control
    {
        Bitmap img;
        public string Note = "";
        public WidgetPreview() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
        public void SetImage(Bitmap b) { if (img != null) img.Dispose(); img = b; Invalidate(); }
        protected override void Dispose(bool disposing) { if (disposing && img != null) img.Dispose(); base.Dispose(disposing); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Lz.Back(this));
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            float k = Lz.K;
            using (GraphicsPath p = Lz.Round(r, 10 * k))
            using (LinearGradientBrush lg = new LinearGradientBrush(new RectangleF(0, 0, Width, Height + 1), Color.FromArgb(99, 118, 138), Color.FromArgb(59, 64, 73), 90f))
                g.FillPath(lg, p);
            if (img != null && Note.Length == 0)
            {
                // cabe inteiro quando dá; widget alto (torre, resultado) não encolhe abaixo de 60%: mostra o começo e esmaece embaixo
                float fitW = (Width - 24f * k) / img.Width, fitH = (Height - 20f * k) / img.Height;
                float sc = Math.Min(1f, Math.Min(fitW, Math.Max(0.6f, fitH)));
                float w = img.Width * sc, h = img.Height * sc;
                bool cut = h > Height - 20 * k;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (GraphicsPath clip = Lz.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 10 * k))
                {
                    g.SetClip(clip);
                    g.DrawImage(img, (Width - w) / 2, cut ? 12 * k : (Height - h) / 2, w, h);
                    if (cut)
                        using (LinearGradientBrush fade = new LinearGradientBrush(new RectangleF(0, Height - 56 * k, Width, 57 * k), Color.FromArgb(0, 59, 64, 73), Color.FromArgb(255, 59, 64, 73), 90f))
                            g.FillRectangle(fade, 0, Height - 56 * k, Width, 56 * k);
                    g.ResetClip();
                }
            }
            else if (Note.Length > 0)
                TextRenderer.DrawText(g, Note, Lz.Body, ClientRectangle, Color.FromArgb(225, 230, 236), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }
}
