using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ BATALHA
    public sealed class TvBattlePainter : TvPainter
    {
        const float W = 336, HEAD = 30, RH = 32, GW = 98;
        readonly List<KeyValuePair<double, double>> hist = new List<KeyValuePair<double, double>>();
        string pair = "";
        public TvBattlePainter() : base("tv_batalha", "TV: Batalha", 0.835f, 0.025f) { Hz = 6; }
        public override SizeF Measure(Ctx c) { return new SizeF(W, HEAD + RH * 2); }
        public override bool HasContent(Ctx c) { return Live(c) && c.B.BFrente >= 0 && c.B.Car(c.B.BFrente) != null && c.B.Car(c.B.BTras) != null; }

        public override void Paint(Graphics g, Ctx c)
        {
            float h = HEAD + RH * 2;
            if (!HasContent(c)) { hist.Clear(); pair = ""; Placeholder(g, c, W, h, "BATALHA (aparece quando há disputa)"); return; }
            BModel m = c.B;
            BCar f = m.Car(m.BFrente), t = m.Car(m.BTras);
            string key = f.I + "-" + t.I;
            if (key != pair) { pair = key; hist.Clear(); }
            hist.Add(new KeyValuePair<double, double>(c.Time, m.BGap));
            while (hist.Count > 0 && c.Time - hist[0].Key > 4) hist.RemoveAt(0);
            double delta = hist[0].Value - m.BGap;

            Theme.Fill(g, Theme.Solid, 0, 0, W, h);
            Theme.Fill(g, Over, 0, 0, W, HEAD);
            Theme.Fill(g, Theme.Orange, 0, 0, 5, HEAD);
            Theme.Txt(g, "BATALHA PELA P" + m.BPos, Theme.SB(14), Theme.Text, 15, 0, 190, HEAD, -1);
            // a seta diz se a diferença está caindo ou abrindo
            string tr = delta > 0.05 ? "▼ APROXIMANDO" : (delta < -0.05 ? "▲ AFASTANDO" : "ESTÁVEL");
            Theme.Txt(g, tr, Theme.SB(12), delta > 0.05 ? Theme.Green : (delta < -0.05 ? Theme.Orange : Theme.Dim), W - 160, 0, 150, HEAD, 1);
            Row(g, f, HEAD);
            Row(g, t, HEAD + RH);
            Theme.Fill(g, Over, W - GW, HEAD, GW, RH * 2);
            Theme.Txt(g, m.BGap.ToString("0.00", CI), Theme.MB(30), Theme.Text, W - GW, HEAD + 4, GW, 40, 0);
            Theme.Txt(g, "SEG", Theme.SB(12), Theme.Faint, W - GW, HEAD + 41, GW, 18, 0);
        }

        static void Row(Graphics g, BCar car, float y)
        {
            PosBlock(g, car.Pos, 0, y + 1, RH - 2, PosBg, Theme.Text);
            Theme.Fill(g, car.Cor, 44, y + 9, 3, RH - 18);
            Theme.Txt(g, Upper(car.Nome), Theme.SB(15.5f), Theme.Text, 54, y, W - GW - 60, RH, -1);
        }
    }
}
