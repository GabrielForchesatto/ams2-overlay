using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    /// <summary>
    /// Gráficos de transmissão desenhados direto na tela (modo transmissão), sem depender do OBS.
    /// Visual 2.0: a mesma família dos widgets de pilotagem, com fundo sólido, corte angular e caixa alta, como
    /// gráfico de TV. Cada linha é um bloco separado; a posição fica num bloco inclinado.
    /// </summary>
    public abstract class TvPainter : Painter
    {
        protected TvPainter(string key, string title, float dx, float dy) : base(key, title, dx, dy) { Group = "transmissao"; }

        protected static bool Live(Ctx c) { return c.B != null && c.B.Conectado && c.B.Lista.Count > 0; }
        public override bool HasContent(Ctx c) { return Live(c); }
        protected static Color Acc(Ctx c) { return c.B != null ? c.B.Cor : Theme.Accent; }

        protected static readonly Color Gold = Color.FromArgb(226, 185, 59), GoldInk = Color.FromArgb(32, 23, 0);
        protected static readonly Color Silver = Color.FromArgb(195, 201, 209), Bronze = Color.FromArgb(197, 138, 85);
        protected static readonly Color Over = Color.FromArgb(20, 255, 255, 255);   // faixa um tom acima do fundo sólido
        protected static readonly Color PosBg = Color.FromArgb(52, 56, 64);
        protected static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        protected const float GAPY = 2;

        protected static string Bonito(string s)
        {
            switch (s)
            {
                case "CLASSIFICACAO": return "CLASSIFICAÇÃO";
                case "SESSAO": return "SESSÃO";
                case "VOLTA DE APRESENTACAO": return "VOLTA DE APRESENTAÇÃO";
                case "LIDER": return "LÍDER";
                default: return s ?? "";
            }
        }

        protected static string Upper(string s) { return (s ?? "").ToUpperInvariant(); }

        /// <summary>Bloco com o lado direito inclinado (o corte que dá a cara de TV).</summary>
        protected static void Slant(Graphics g, Color c, float x, float y, float w, float h, float cut)
        {
            g.FillPolygon(Theme.B(c), new[] { new PointF(x, y), new PointF(x + w, y), new PointF(x + w - cut, y + h), new PointF(x, y + h) });
        }

        /// <summary>Posição num bloco inclinado, no começo da linha.</summary>
        protected static void PosBlock(Graphics g, uint pos, float x, float y, float h, Color bg, Color fg)
        {
            Slant(g, bg, x, y, 37, h, 8);
            Theme.Txt(g, pos.ToString(CI), Theme.MB(15.5f), fg, x, y, 31, h + 1, 0);
        }

        /// <summary>Faixa da bandeira: verde, amarela, FCY (listrada), vermelha ou quadriculada.</summary>
        protected static void FlagStrip(Graphics g, string band, float x, float y, float w, float h)
        {
            switch (band)
            {
                case "amarela": Theme.Fill(g, Theme.Yellow, x, y, w, h); break;
                case "vermelha": Theme.Fill(g, Theme.Red, x, y, w, h); break;
                case "fcy":
                    Theme.Fill(g, Color.FromArgb(34, 34, 34), x, y, w, h);
                    for (float sx = x - h; sx < x + w; sx += 14)
                        g.FillPolygon(Theme.B(Theme.Yellow), new[] { new PointF(Math.Max(x, sx), y), new PointF(Math.Min(x + w, sx + 7), y), new PointF(Math.Min(x + w, sx + 7 + h), y + h), new PointF(Math.Max(x, sx + h), y + h) });
                    break;
                case "quadriculada":
                    float q = Math.Max(3, Math.Min(w, h));
                    for (int i = 0; i * q < w; i++)
                        for (int j = 0; j * q < h; j++)
                            Theme.Fill(g, (i + j) % 2 == 0 ? Color.White : Color.FromArgb(17, 17, 17), x + i * q, y + j * q, Math.Min(q, w - i * q), Math.Min(q, h - j * q));
                    break;
                case "": break;
                default: Theme.Fill(g, Theme.Green, x, y, w, h); break;
            }
        }

        /// <summary>"VOLTA 4/20", tempo restante ou estado final, alinhado à direita em (right, y).</summary>
        protected static float Progress(Graphics g, BModel m, float right, float y, float h, float size)
        {
            Font big = Theme.MB(size), small = Theme.M(size * 0.72f), cap = Theme.SB(size * 0.55f);
            if (m.Finalizada) { Theme.Txt(g, "BANDEIRADA", cap, Theme.Dim, right - 200, y, 200, h, 1); return 80; }
            if (m.Restante >= 0)
            {
                string t = Theme.Clock(m.Restante);
                Theme.Txt(g, t, big, Theme.Text, right - 200, y, 200, h, 1);
                return Theme.Measure(t, big);
            }
            if (m.Voltas > 0)
            {
                if (m.Corrida && m.Volta >= m.Voltas) { Theme.Txt(g, "ÚLTIMA VOLTA", cap, Theme.Yellow, right - 200, y, 200, h, 1); return 90; }
                string tot = "/" + m.Voltas, cur = Math.Min(m.Volta, m.Voltas).ToString(CI);
                float wt = Theme.Measure(tot, small), wc = Theme.Measure(cur, big), wl = Theme.Measure("VOLTA", cap) + 6;
                Theme.Txt(g, tot, small, Theme.Dim, right - wt, y + 1, wt + 2, h, -1);
                Theme.Txt(g, cur, big, Theme.Text, right - wt - wc, y, wc + 2, h, -1);
                Theme.Txt(g, "VOLTA", cap, Theme.Dim, right - wt - wc - wl, y + 1, wl, h, -1);
                return wt + wc + wl;
            }
            return 0;
        }

        protected static void Placeholder(Graphics g, Ctx c, float w, float h, string text)
        {
            Theme.Panel(g, w, h);
            Theme.Txt(g, text, Theme.SB(13), Theme.Dim, 0, 0, w, h, 0);
        }
    }
}
