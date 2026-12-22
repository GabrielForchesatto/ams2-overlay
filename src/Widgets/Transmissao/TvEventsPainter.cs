using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ EVENTOS
    public sealed class TvEventsPainter : TvPainter
    {
        const float W = 336, CH = 48, BW = 50;
        public TvEventsPainter() : base("tv_eventos", "TV: Eventos", 0.835f, 0.135f) { Hz = 12; }

        List<BEvent> Recent(Ctx c)
        {
            List<BEvent> l = new List<BEvent>();
            if (!Live(c)) return l;
            float dur = Math.Max(2, c.Cfg.GetI(Key, "segundos", 8));
            for (int k = c.B.Eventos.Count - 1; k >= 0 && l.Count < 4; k--)
                if (c.B.Eventos[k].Idade < dur) l.Add(c.B.Eventos[k]);
            return l;
        }

        public override SizeF Measure(Ctx c)
        {
            int n = Math.Max(1, Recent(c).Count);
            return new SizeF(W + 40, n * (CH + GAPY) - GAPY);
        }

        public override bool HasContent(Ctx c) { return Recent(c).Count > 0; }

        static Color Kind(string t)
        {
            switch (t)
            {
                case "volta_rapida": return Theme.Purple;
                case "box": case "box_saida": case "bandeira": return Theme.Yellow;
                case "ultrapassagem": case "bandeira_verde": case "largada": return Theme.Green;
                case "abandono": case "bandeira_vermelha": return Theme.Red;
                case "bandeirada": return Color.White;
                default: return Theme.Accent;
            }
        }

        /// <summary>Sigla do bloco colorido: a posição disputada na ultrapassagem, duas ou três letras nos outros.</summary>
        static string Code(BEvent e, ref string title)
        {
            switch (e.Tipo)
            {
                case "ultrapassagem":
                    int i = title.LastIndexOf('P');
                    if (i > 0 && i < title.Length - 1 && char.IsDigit(title[i + 1])) { string c = title.Substring(i).Trim(); title = title.Substring(0, i).Trim(); return c; }
                    return ">>";
                case "volta_rapida": return "VR";
                case "box": return "BOX";
                case "box_saida": return "SAI";
                case "largada": case "bandeira_verde": return "GO";
                case "bandeira": return "FCY";
                case "bandeira_vermelha": return "!";
                case "abandono": return "FORA";
                case "bandeirada": return "FIM";
                default: return "·";
            }
        }

        public override void Paint(Graphics g, Ctx c)
        {
            List<BEvent> l = Recent(c);
            if (l.Count == 0) { Placeholder(g, c, W, CH, "EVENTOS (aparecem durante a corrida)"); return; }
            float y = 0;
            foreach (BEvent e in l)
            {
                float x = (float)Math.Max(0, 1 - e.Idade / 0.35) * 40;   // entra deslizando da direita
                Color k = Kind(e.Tipo);
                string title = Upper(e.Titulo);
                string code = Code(e, ref title);
                Theme.Fill(g, Theme.Solid, x, y, W, CH);
                Slant(g, k, x, y, BW, CH, 9);
                Theme.Txt(g, code, Theme.MB(code.Length > 3 ? 12.5f : 15.5f), Theme.On(k), x, y, BW - 8, CH + 1, 0);
                Theme.Txt(g, title, Theme.SB(12), k == Color.White ? Theme.Dim : k, x + BW + 8, y + 6, W - BW - 16, 18, -1);
                Theme.Txt(g, e.Texto, Theme.S(15), Theme.Text, x + BW + 8, y + 23, W - BW - 16, 20, -1);
                y += CH + GAPY;
            }
        }
    }
}
