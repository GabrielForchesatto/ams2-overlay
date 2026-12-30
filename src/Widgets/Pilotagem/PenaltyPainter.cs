using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ PUNIÇÕES (v2.4)
    /// <summary>
    /// Sua punição em destaque e o que fazer (desclassificado, drive-through, stop &amp; go, advertência ou volta
    /// inválida), com os contadores da sessão embaixo. Aparece só quando há algo. Dados: PenaltyTracker.
    /// </summary>
    public sealed class PenaltyPainter : Painter
    {
        const float W = 340, MAIN = 58, STATS = 48, BLK = 10;
        public PenaltyPainter() : base("punicoes", "Punições", 0.40f, 0.27f) { Hz = 6; }
        /// <summary>Prévia do painel: mostra um drive-through de exemplo com contadores de exemplo.</summary>
        public static bool Example;

        /// <summary>Cor do fundo e da letra da etiqueta de cada punição (coluna Pun. da Classificação).</summary>
        public static void TagColors(string tag, out Color bg, out Color fg)
        {
            switch (tag)
            {
                case "DT": case "SG": bg = Theme.Orange; fg = Color.FromArgb(36, 16, 0); break;
                case "ADV": bg = Color.FromArgb(236, 236, 236); fg = Color.FromArgb(17, 17, 17); break;
                default: bg = Color.FromArgb(17, 17, 19); fg = Color.White; break; // DSQ
            }
        }

        sealed class State { public string Big, Hint; public Color Col; public bool BlackWhite, Stats; }

        PenaltyTracker.Car Me(Ctx c)
        {
            if (c.T == null || c.D.Player < 0) return null;
            return c.T.Pen.Get(c.D.Name(c.D.Player));
        }

        State Now(Ctx c)
        {
            bool counters0 = c.Cfg.GetB(Key, "contadores", true);
            if (Example) return new State { Big = "DRIVE-THROUGH", Hint = "Entre nos boxes para cumprir", Col = Theme.Orange, Stats = counters0 };
            PenaltyTracker.Car me = Me(c);
            if (me == null) return null;
            bool counters = c.Cfg.GetB(Key, "contadores", true);
            if (me.Dsq) return new State { Big = "DESCLASSIFICADO", Hint = "Bandeira preta", Col = Color.FromArgb(20, 20, 22), Stats = counters };
            if (me.Pending == "DT") return new State { Big = "DRIVE-THROUGH", Hint = "Entre nos boxes para cumprir", Col = Theme.Orange, Stats = counters };
            if (me.Pending == "SG") return new State { Big = "STOP & GO", Hint = "Entre nos boxes e pare para cumprir", Col = Theme.Orange, Stats = counters };
            if (me.Warned) return new State { Big = "ADVERTÊNCIA", Hint = "Conduta: a próxima pode virar punição", BlackWhite = true, Stats = counters };
            // volta inválida: aviso só por alguns segundos depois de invalidar (5 por padrão, pedido do autor na 2.6)
            double secs = Math.Max(1, c.Cfg.GetF(Key, "segundos_invalida", 5f));
            if (me.LapInvalid && me.InvalidAt >= 0 && c.T.Clock - me.InvalidAt <= secs) return new State { Big = "VOLTA INVÁLIDA", Hint = "Não conta para o tempo · " + me.Invalid + "ª nesta sessão", Col = Theme.Yellow };
            return null;
        }

        public override bool HasContent(Ctx c) { return Now(c) != null; }

        State Shown(Ctx c, out bool real)
        {
            State s = Now(c);
            real = s != null;
            if (!real) s = new State { Big = "PUNIÇÕES", Hint = "Aparece quando houver punição ou volta inválida", Col = Theme.Faint, Stats = c.Cfg.GetB(Key, "contadores", true) };
            return s;
        }

        public override SizeF Measure(Ctx c)
        {
            bool real;
            State s = Shown(c, out real);
            return new SizeF(W, MAIN + (s.Stats ? STATS : 0));
        }

        public override void Paint(Graphics g, Ctx c)
        {
            bool real;
            State s = Shown(c, out real);
            if (!real && c.Locked) return;
            float h = MAIN + (s.Stats ? STATS : 0);
            Theme.Panel(g, W, h);

            // faixa de cor à esquerda (preta e branca na diagonal na advertência), com os cantos do painel
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddArc(0, 0, 20, 20, 180, 90);
                p.AddLine(10, 0, BLK, 0);
                p.AddLine(BLK, 0, BLK, MAIN);
                p.AddLine(BLK, MAIN, 0, MAIN);
                p.CloseFigure();
                if (s.BlackWhite)
                {
                    Region old = g.Clip;
                    g.SetClip(p, CombineMode.Intersect);
                    Theme.Fill(g, Color.FromArgb(20, 20, 22), 0, 0, BLK, MAIN);
                    g.FillPolygon(Theme.B(Color.FromArgb(236, 236, 236)), new[] { new PointF(0, 0), new PointF(BLK, 0), new PointF(0, MAIN) });
                    g.Clip = old;
                }
                else g.FillPath(Theme.B(s.Col), p);
            }
            Theme.Txt(g, s.Big, Theme.SB(22), real ? Theme.Text : Theme.Dim, BLK + 14, 6, W - BLK - 24, 28, -1);
            Theme.Txt(g, s.Hint, Theme.S(13), Theme.Dim, BLK + 14, 33, W - BLK - 24, 18, -1);

            if (!s.Stats) return;
            Theme.Fill(g, Color.FromArgb(18, 255, 255, 255), 0, MAIN, W, 1);
            PenaltyTracker.Car me = Me(c);
            int[] v = Example ? new[] { 3, 1, 0 } : new[] { me != null ? me.Invalid : 0, me != null ? me.Warnings : 0, me != null ? me.Served : 0 };
            string[] lbl = { "Inválidas", v[1] == 1 ? "Advertência" : "Advertências", v[2] == 1 ? "Cumprida" : "Cumpridas" };
            float cw = W / 3f;
            for (int k = 0; k < 3; k++)
            {
                Theme.Txt(g, v[k].ToString(CultureInfo.InvariantCulture), Theme.MB(18), real ? Theme.Text : Theme.Dim, k * cw, MAIN + 4, cw, 24, 0);
                Theme.Caption(g, lbl[k], Theme.Faint, k * cw, MAIN + 27, cw, 16, 0);
            }
        }
    }
}
