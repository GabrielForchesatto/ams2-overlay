using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ PAINEL (marcha, velocidade, giro)
    public sealed class DashPainter : Painter
    {
        const float W = 304, H = 132;
        const int SEG = 10;
        public DashPainter() : base("painel", "Painel", 0.43f, 0.80f) { }
        public override SizeF Measure(Ctx c) { return new SizeF(W, H); }

        public override void Paint(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            Theme.Panel(g, W, H);
            float max = d.mMaxRPM > 0 ? d.mMaxRPM : 9000;
            float f = Math.Max(0, Math.Min(1, d.mRpm / max));
            float shift = c.Cfg.GetF(Key, "troca_marcha", 0.96f);
            bool atShift = f >= shift, flash = atShift && ((int)(c.Time * 10)) % 2 == 0;

            // luz de troca: barra segmentada que enche de 65% do giro até o ponto de troca; no ponto, pisca em azul
            float start = Math.Min(shift - 0.05f, 0.65f);
            float lit = (f - start) / Math.Max(0.01f, shift - start) * SEG;
            float gapS = 3, segW = (W - 24 - gapS * (SEG - 1)) / SEG;
            for (int k = 0; k < SEG; k++)
            {
                Color on = atShift ? Theme.Blue : (k < 6 ? Theme.Green : (k < 8 ? Theme.Yellow : Theme.Red));
                bool isOn = atShift ? flash : lit > k + 0.5f;
                Theme.Round(g, isOn ? on : Ui.TrackBg, 12 + k * (segW + gapS), 11, segW, 7, 3.5f);
            }

            // marcha: o maior elemento
            string gear = d.mGear < 0 ? "R" : (d.mGear == 0 ? "N" : d.mGear.ToString(CultureInfo.InvariantCulture));
            Color gcol = atShift ? Theme.Blue : (gear == "N" ? Theme.Yellow : (gear == "R" ? Theme.Red : Theme.Text));
            Theme.Txt(g, gear, Theme.MB(66), gcol, 8, 22, 58, 72, 0);

            float kmh = d.mSpeed * 3.6f;
            bool mph = c.Cfg.Get(Key, "velocidade", "kmh").ToLowerInvariant() == "mph";
            float spd = mph ? kmh / 1.609344f : kmh;
            Theme.Txt(g, ((int)Math.Round(spd)).ToString(CultureInfo.InvariantCulture), Theme.MB(36), Theme.Text, 78, 26, 110, 42, -1);
            Theme.Caption(g, mph ? "mph" : "km/h", Theme.Faint, 79, 66, 80, 16, -1);

            Theme.Caption(g, "rpm", Theme.Faint, W - 12 - 90, 28, 90, 16, 1);
            Theme.Txt(g, ((int)d.mRpm).ToString(CultureInfo.InvariantCulture), Theme.M(17), atShift ? Theme.Blue : Theme.Dim, W - 12 - 90, 44, 90, 22, 1);

            // estados (limitador, DRS, P2P), à direita, sob o giro
            float tagR = W - 12;
            if ((d.mCarFlags & SM.CAR_SPEED_LIMITER) != 0) { Theme.Chip(g, "PIT", Theme.Yellow, Color.Black, tagR - 34, 70, 34, 17); tagR -= 38; }
            if ((d.mDrsState & SM.DRS_ACTIVE) != 0) { Theme.Chip(g, "DRS", Theme.Green, Color.Black, tagR - 34, 70, 34, 17); tagR -= 38; }
            else if ((d.mDrsState & SM.DRS_AVAILABLE_NOW) != 0) { Theme.Chip(g, "DRS", Theme.Yellow, Color.Black, tagR - 34, 70, 34, 17); tagR -= 38; }
            if (d.mBoostActive) Theme.Chip(g, "P2P", Theme.Purple, Color.Black, tagR - 34, 70, 34, 17);

            float bb = d.mBrakeBias;
            if (bb > 0 && c.Cfg.GetB(Key, "inverter_balanco", false)) bb = 1 - bb;
            float cw = (W - 24 - 12) / 3f, cy = 96;
            string[] lbl = { "ABS", "TC", "FREIO" };
            string[] val = { d.mAntiLockSetting >= 0 ? d.mAntiLockSetting.ToString() : "-", d.mTractionControlSetting >= 0 ? d.mTractionControlSetting.ToString() : "-",
                             bb > 0 ? (bb * 100).ToString("0.0", CultureInfo.InvariantCulture) : "-" };
            for (int k = 0; k < 3; k++)
            {
                float x = 12 + k * (cw + 6);
                Ui.Cell(g, x, cy, cw, 26);
                Ui.LabelValue(g, lbl[k], val[k], x, cy, cw, 27);
            }
        }
    }
}
