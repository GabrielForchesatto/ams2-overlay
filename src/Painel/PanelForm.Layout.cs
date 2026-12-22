using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace AMS2Overlay
{
    sealed partial class PanelForm
    {
        // ------------------------------------------------------------ LAYOUT
        LayoutCanvas canvas;
        CheckBox snap;
        Label lockHint;
        bool dragging;
        OverlayWindow dragWin;
        Point dragStartMouse, dragStartPos;

        sealed class LayoutCanvas : Panel
        {
            public LayoutCanvas() { DoubleBuffered = true; ResizeRedraw = true; }
        }

        Panel BuildLayout()
        {
            Panel p = Page("Layout na tela", "Arraste os widgets no desenho abaixo: as janelas reais acompanham. Duplo clique abre as opções do widget.");
            canvas = new LayoutCanvas { Location = new Point(26, 90), Size = new Size(740, 420), BackColor = Bg2, Cursor = Cursors.Default };
            canvas.Paint += PaintCanvas;
            canvas.MouseDown += CanvasDown;
            canvas.MouseMove += CanvasMove;
            canvas.MouseUp += CanvasUp;
            canvas.MouseDoubleClick += (s, e) =>
            {
                OverlayWindow w = HitTest(e.Location);
                if (w == null) return;
                ShowPage("widgets");
                list.SelectedIndex = app.wins.IndexOf(w);
            };
            p.Controls.Add(canvas);

            snap = Chk("Encaixar em grade de 10 px", 26, 524);
            snap.Checked = cfg.GetB("geral", "grade_layout", true);
            snap.CheckedChanged += (s, e) => { if (loading) return; cfg.Set("geral", "grade_layout", snap.Checked); cfg.Save(); };
            p.Controls.Add(snap);
            Button bReset = Btn("Restaurar posições padrão", 556, 518, 210, false);
            bReset.Click += (s, e) => { if (Confirm("Voltar todos os widgets para a posição padrão?")) { app.ResetPositions(); canvas.Invalidate(); } };
            p.Controls.Add(bReset);
            Button bUnlock = Btn("Destravar para ver na tela", 300, 518, 246, false);
            bUnlock.Click += (s, e) => { app.SetLocked(!app.Locked); RefreshLive(); };
            p.Controls.Add(bUnlock);
            lockHint = Wrap("Travado e fora da pista, os widgets ficam escondidos. Destrave para vê-los na tela enquanto arruma.", 26, 558, 510, 40, Dim);
            p.Controls.Add(lockHint);
            // graficos de TV: a demonstracao liga o modo transmissao, e este desenho passa a mostrar os widgets de TV
            return p;
        }


        Rectangle Virtual() { return SystemInformation.VirtualScreen; }

        /// <summary>Escala e deslocamento da tela virtual (todos os monitores) para o desenho.</summary>
        void Map(out float sc, out float ox, out float oy)
        {
            Rectangle v = Virtual();
            float pad = 14 * Lz.K;
            sc = Math.Min((canvas.Width - 2 * pad) / v.Width, (canvas.Height - 2 * pad) / v.Height);
            ox = (canvas.Width - v.Width * sc) / 2 - v.Left * sc;
            oy = (canvas.Height - v.Height * sc) / 2 - v.Top * sc;
        }

        RectangleF WidgetRect(OverlayWindow w, float sc, float ox, float oy)
        {
            Size sz = app.WidgetSize(w);
            int x = cfg.GetI(w.P.Key, "x", w.Left), y = cfg.GetI(w.P.Key, "y", w.ContentTop);
            return new RectangleF(ox + x * sc, oy + y * sc, Math.Max(6, sz.Width * sc), Math.Max(6, sz.Height * sc));
        }

        OverlayWindow HitTest(Point pt)
        {
            float sc, ox, oy; Map(out sc, out ox, out oy);
            for (int i = app.wins.Count - 1; i >= 0; i--)
            {
                OverlayWindow w = app.wins[i];
                if (w.P.Group != app.Mode || !cfg.GetB(w.P.Key, "ativo", w.P.DefOn)) continue;
                if (WidgetRect(w, sc, ox, oy).Contains(pt)) return w;
            }
            return null;
        }

        void PaintCanvas(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float sc, ox, oy; Map(out sc, out ox, out oy);
            int n = 1;
            foreach (Screen s in Screen.AllScreens)
            {
                RectangleF r = new RectangleF(ox + s.Bounds.Left * sc, oy + s.Bounds.Top * sc, s.Bounds.Width * sc, s.Bounds.Height * sc);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(58, 64, 76))) g.FillRectangle(b, r);
                using (Pen pen = new Pen(Color.FromArgb(90, 98, 112))) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                string label = "Monitor " + n + (s.Primary ? " (principal)" : "") + "  " + s.Bounds.Width + "x" + s.Bounds.Height;
                using (SolidBrush b = new SolidBrush(Dim)) g.DrawString(label, FBody, b, r.X + 6 * Lz.K, r.Bottom - 24 * Lz.K);
                n++;
            }
            using (Font small = new Font("Segoe UI", 8.5f * Lz.K))
                foreach (OverlayWindow w in app.wins)
                {
                    if (w.P.Group != app.Mode || !cfg.GetB(w.P.Key, "ativo", w.P.DefOn)) continue;
                    RectangleF r = WidgetRect(w, sc, ox, oy);
                    bool sel = w == dragWin || w == selected;
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(sel ? 200 : 150, 0, 120, 190))) g.FillRectangle(b, r);
                    using (Pen pen = new Pen(sel ? Color.White : Acc, sel ? 2 : 1)) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                    StringFormat f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
                    using (SolidBrush b = new SolidBrush(Color.White)) g.DrawString(w.P.Title, small, b, r, f);
                }
        }

        void CanvasDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            dragWin = HitTest(e.Location);
            if (dragWin == null) return;
            selected = dragWin;
            dragging = true;
            dragStartMouse = e.Location;
            dragStartPos = new Point(cfg.GetI(dragWin.P.Key, "x", dragWin.Left), cfg.GetI(dragWin.P.Key, "y", dragWin.ContentTop));
            canvas.Cursor = Cursors.SizeAll;
            canvas.Invalidate();
        }

        void CanvasMove(object sender, MouseEventArgs e)
        {
            if (!dragging) { canvas.Cursor = HitTest(e.Location) != null ? Cursors.Hand : Cursors.Default; return; }
            float sc, ox, oy; Map(out sc, out ox, out oy);
            int x = dragStartPos.X + (int)Math.Round((e.X - dragStartMouse.X) / sc);
            int y = dragStartPos.Y + (int)Math.Round((e.Y - dragStartMouse.Y) / sc);
            if (snap.Checked) { x = (int)Math.Round(x / 10.0) * 10; y = (int)Math.Round(y / 10.0) * 10; }
            app.MoveWidget(dragWin, x, y, false);
            canvas.Invalidate();
        }

        void CanvasUp(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            dragging = false;
            cfg.Save();
            canvas.Cursor = Cursors.Default;
            dragWin = null;
            canvas.Invalidate();
        }
    }
}
