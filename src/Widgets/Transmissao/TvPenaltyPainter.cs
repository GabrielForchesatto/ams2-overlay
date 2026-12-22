using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ PUNIÇÕES DA TV (v2.4)
    /// <summary>
    /// Quem está punido, de todos os pilotos: drive-through e stop &amp; go pendentes, desclassificados, advertências do
    /// último minuto e "cumpriu" dos últimos 30 s. Some quando não há nada. Dados: BModel.Punicoes (PenaltyTracker).
    /// </summary>
    public sealed class TvPenaltyPainter : TvPainter
    {
        const float W = 380, HEAD = 30, RH = 42, BW = 64;
        public TvPenaltyPainter() : base("tv_punicoes", "TV: Punições", 0.835f, 0.45f) { Hz = 4; }

        List<BPen> Rows(Ctx c) { return Live(c) ? c.B.Punicoes : new List<BPen>(); }
        public override bool HasContent(Ctx c) { return Rows(c).Count > 0; }

        public override SizeF Measure(Ctx c)
        {
            int n = Rows(c).Count;
            return n == 0 ? new SizeF(W, HEAD + RH) : new SizeF(W, HEAD + n * (RH + GAPY));
        }

        /// <summary>Cor do bloco e da letra de cada tipo.</summary>
        public static void Colors(string tipo, out Color bg, out Color fg)
        {
            switch (tipo)
            {
                case "DT": case "SG": bg = Theme.Orange; fg = Color.FromArgb(36, 16, 0); break;
                case "ADV": bg = Color.FromArgb(236, 236, 236); fg = Color.FromArgb(17, 17, 17); break;
                case "DSQ": bg = Color.FromArgb(17, 17, 19); fg = Color.White; break;
                default: bg = PosBg; fg = Theme.Dim; break; // OK (cumpriu)
            }
        }

        public override void Paint(Graphics g, Ctx c)
        {
            List<BPen> l = Rows(c);
            if (l.Count == 0) { Placeholder(g, c, W, HEAD + RH, "PUNIÇÕES (aparecem quando houver)"); return; }
            Theme.Fill(g, Color.FromArgb(26, 29, 35), 0, 0, W, HEAD);
            Theme.Fill(g, Theme.Orange, 0, 0, 5, HEAD);
            Theme.Txt(g, "PUNIÇÕES", Theme.SB(13), Theme.Text, 14, 0, W - 28, HEAD, -1);
            float y = HEAD + GAPY;
            foreach (BPen p in l)
            {
                bool done = p.Tipo == "OK";
                Color bg, fg;
                Colors(p.Tipo, out bg, out fg);
                Theme.Fill(g, Theme.Solid, 0, y, W, RH);
                Slant(g, bg, 0, y, BW, RH, 9);
                if (p.Tipo == "DSQ") using (Pen pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1f)) g.DrawRectangle(pen, 0.5f, y + 0.5f, BW - 10, RH - 1);
                Theme.Txt(g, p.Tipo, Theme.SB(13), fg, 0, y, BW - 8, RH + 1, 0);
                Color name = done ? Theme.Dim : Theme.Text;
                Theme.Txt(g, p.Nome, Theme.SB(15.5f), name, BW + 8, y + 3, W - BW - 70, 20, -1);
                Theme.Txt(g, p.Texto, Theme.S(12.5f), Theme.Dim, BW + 8, y + 21, W - BW - 70, 18, -1);
                if (p.Volta > 0) Theme.Txt(g, "V " + p.Volta.ToString(CI), Theme.M(13), Theme.Dim, W - 58, y, 48, RH, 1);
                y += RH + GAPY;
            }
        }
    }
}
