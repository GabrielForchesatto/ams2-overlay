using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ PNEUS
    public sealed class TyresPainter : Painter
    {
        const float W = 272, BW = 125, BH = 62;
        public TyresPainter() : base("pneus", "Pneus", 0.80f, 0.70f) { Hz = 5; }
        public override SizeF Measure(Ctx c) { return new SizeF(W, 8 + BH + 6 + BH + 8); }

        static float ToPsi(float v)
        {
            if (v <= 0) return -1;
            if (v < 8) return v * 14.5038f;       // bar
            if (v > 80) return v / 6.89476f;      // kPa
            return v;                              // psi
        }

        public override void Paint(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            SizeF sz = Measure(c);
            Theme.Panel(g, W, sz.Height);
            float lo = c.Cfg.GetF(Key, "temp_ideal_min", 75), hi = c.Cfg.GetF(Key, "temp_ideal_max", 100);
            string unit = c.Cfg.Get(Key, "pressao", "psi").ToLowerInvariant();
            bool three = c.Cfg.GetB(Key, "tres_temperaturas", false), brakes = c.Cfg.GetB(Key, "freios", false);
            for (int k = 0; k < 4; k++)
                Tyre(g, d, k, 8 + (k % 2) * (BW + 6), 8 + (k / 2) * (BH + 6), lo, hi, unit, three, brakes);
        }

        /// <summary>Um bloco por pneu, na posição dele no carro. A cor do bloco é a temperatura; a barrinha, o desgaste.</summary>
        static void Tyre(Graphics g, SharedMemory d, int k, float x, float y, float lo, float hi, string unit, bool three, bool brakes)
        {
            float[] t = { d.mTyreTempLeft[k], d.mTyreTempCenter[k], d.mTyreTempRight[k] };
            if (t[0] <= 0 && t[1] <= 0 && t[2] <= 0) { t[0] = t[1] = t[2] = d.mTyreTemp[k]; }
            float avg = (t[0] + t[1] + t[2]) / 3f;
            Color heat = Theme.Heat(avg, lo, hi);
            Color bg = avg > 0 ? Color.FromArgb(255, (int)(heat.R * 0.74f), (int)(heat.G * 0.74f), (int)(heat.B * 0.74f)) : Color.FromArgb(255, 52, 56, 64);
            Theme.Round(g, bg, x, y, BW, BH, 7);
            if (three && avg > 0)
                Theme.Txt(g, Math.Round(t[0]) + " " + Math.Round(t[1]) + " " + Math.Round(t[2]), Theme.MB(18), Color.White, x + 10, y + 5, BW - 16, 28, -1);
            else
                Theme.Txt(g, avg > 0 ? ((int)Math.Round(avg)) + "°" : "-", Theme.MB(25), Color.White, x + 10, y + 4, BW - 16, 30, -1);

            float psi = ToPsi(d.mAirPressure[k]);
            string ps = "-";
            if (psi > 0)
            {
                if (unit == "bar") ps = (psi / 14.5038f).ToString("0.00", CultureInfo.InvariantCulture) + " bar";
                else if (unit == "kpa") ps = ((int)Math.Round(psi * 6.89476f)).ToString(CultureInfo.InvariantCulture) + " kPa";
                else ps = psi.ToString("0.0", CultureInfo.InvariantCulture) + " psi";
            }
            float bt = d.mBrakeTempCelsius[k];
            if (brakes && bt > 0) ps += "  ·  " + (int)Math.Round(bt) + "°";
            Theme.Txt(g, ps, Theme.S(12.5f), Color.FromArgb(225, 255, 255, 255), x + 10, y + 33, BW - 16, 16, -1);

            float rem = Math.Max(0, Math.Min(1, 1 - d.mTyreWear[k]));
            Theme.Round(g, Color.FromArgb(64, 0, 0, 0), x + 10, y + 52, BW - 20, 4, 2);
            if (rem > 0.01f) Theme.Round(g, Color.FromArgb(235, 255, 255, 255), x + 10, y + 52, Math.Max(4, (BW - 20) * rem), 4, 2);
        }
    }
}
