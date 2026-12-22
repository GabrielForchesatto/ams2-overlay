using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ BARRA DA SESSÃO
    public sealed class TvSessionPainter : TvPainter
    {
        const float H = 46, PAD = 18, CUT = 18;
        public TvSessionPainter() : base("tv_sessao", "TV: Barra da sessão", 0.33f, 0.025f) { Hz = 2; }

        /// <summary>Por padrão faixa da bandeira, liga, sessão e pista (cada uma pode ser desligada); volta/tempo e clima só com a opção "completa".</summary>
        float[] Layout(Ctx c, out string clima)
        {
            BModel m = c.B;
            bool full = c.Cfg.GetB(Key, "completa", false);
            clima = "AR " + Math.Round(m.Ar) + "°  ·  PISTA " + Math.Round(m.Asfalto) + "°  ·  VENTO " + Math.Round(m.Vento) + " km/h" + (m.Chuva > 0.02f ? "  ·  CHUVA " + Math.Round(m.Chuva * 100) + "%" : "");
            float liga = !m.BarraTitulo || string.IsNullOrEmpty(m.Titulo) ? 0 : Theme.Measure(Upper(m.Titulo), Theme.SB(16)) + PAD * 2;
            float tipo = m.BarraSessao ? Theme.Measure(Bonito(m.Tipo), Theme.SB(15.5f)) + PAD * 2 : 0;
            float pista = m.BarraPista ? Theme.Measure(m.Pista, Theme.S(16)) + PAD * 2 : 0;
            float prog = full ? 150 : 0;
            float clim = full ? 26 + Theme.Measure(clima, Theme.M(15)) + PAD * 2 : 0;
            return new[] { m.BarraBandeira ? 9 : 0, liga, tipo, pista, prog, clim };
        }

        public override SizeF Measure(Ctx c)
        {
            if (!Live(c)) return new SizeF(600, H);
            string cl;
            float w = CUT - 6;
            foreach (float s in Layout(c, out cl)) w += s;
            return new SizeF((float)Math.Ceiling(w), H);
        }

        public override void Paint(Graphics g, Ctx c)
        {
            SizeF sz = Measure(c);
            if (!Live(c)) { Placeholder(g, c, sz.Width, H, "BARRA DA SESSÃO (aguardando dados)"); return; }
            BModel m = c.B;
            string clima;
            float[] w = Layout(c, out clima);
            Slant(g, Theme.Solid, 0, 0, sz.Width, H, CUT); // ponta direita inclinada
            float x = 0;
            if (w[0] > 0) FlagStrip(g, m.Bandeira == "" ? "verde" : m.Bandeira, 0, 0, w[0], H); x += w[0];
            if (w[1] > 0)
            {
                Theme.Fill(g, Over, x, 0, w[1], H);
                Theme.Txt(g, Upper(m.Titulo), Theme.SB(16), Theme.Text, x, 0, w[1], H, 0);
                x += w[1];
            }
            if (w[2] > 0) Theme.Txt(g, Bonito(m.Tipo), Theme.SB(15.5f), Acc(c), x, 0, w[2], H, 0); x += w[2];
            if (w[3] > 0) Theme.Txt(g, m.Pista, Theme.S(16), Theme.Text, x, 0, w[3], H, 0); x += w[3];
            if (w[4] > 0)
            {
                Sep(g, x); Progress(g, m, x + w[4] - PAD, 0, H, 24); x += w[4];
                Sep(g, x);
                bool rain = m.Chuva > 0.02f;
                Icon(g, rain, x + PAD, H / 2 - 11);
                Theme.Txt(g, clima, Theme.M(15), rain ? Color.FromArgb(111, 180, 255) : Theme.Dim, x + PAD + 30, 0, w[5] - PAD - 30, H, -1);
            }
        }

        static void Sep(Graphics g, float x) { Theme.Fill(g, Over, x, 0, 1, H); }

        static void Icon(Graphics g, bool rain, float x, float y)
        {
            if (!rain)
            {
                using (Pen p = new Pen(Theme.Yellow, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawEllipse(p, x + 6.5f, y + 6.5f, 9, 9);
                    for (int k = 0; k < 8; k++)
                    {
                        double a = k * Math.PI / 4;
                        g.DrawLine(p, x + 11 + (float)Math.Cos(a) * 8, y + 11 + (float)Math.Sin(a) * 8, x + 11 + (float)Math.Cos(a) * 10.5f, y + 11 + (float)Math.Sin(a) * 10.5f);
                    }
                }
                return;
            }
            Color blue = Color.FromArgb(111, 180, 255);
            using (Pen p = new Pen(blue, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(p, x + 2, y + 4, 10, 10, 90, 180);
                g.DrawArc(p, x + 6, y, 13, 13, 180, 180);
                g.DrawLine(p, x + 7, y + 14, x + 19, y + 14);
                g.DrawArc(p, x + 14, y + 6, 8, 8, 270, 180);
                g.DrawLine(p, x + 8, y + 18, x + 7, y + 21);
                g.DrawLine(p, x + 12, y + 18, x + 11, y + 21);
                g.DrawLine(p, x + 16, y + 18, x + 15, y + 21);
            }
        }
    }
}
