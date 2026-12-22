using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ COMBUSTÍVEL
    public sealed class FuelPainter : Painter
    {
        const float W = 272, H = 100;
        public FuelPainter() : base("combustivel", "Combustível", 0.80f, 0.56f) { Hz = 2; }
        public override SizeF Measure(Ctx c) { return new SizeF(W, H); }

        public override void Paint(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            Theme.Panel(g, W, H);
            float cap = d.mFuelCapacity, fuel = d.mFuelLevel * cap;
            // v3.6: medido; sem volta medida, estimado pelo gasto da volta atual (≈) ou o da sessão anterior
            Tracker.FuelSource src;
            float avg = c.T.FuelEstimate(out src);
            bool approx = src == Tracker.FuelSource.Parcial;
            float lapsFuel = avg > 0 ? fuel / avg : -1;
            ParticipantInfo pi = d.Player >= 0 ? d.mParticipantInfo[d.Player] : new ParticipantInfo();
            float frac = d.mTrackLength > 0 ? pi.mCurrentLapDistance / d.mTrackLength : 0;
            double lapsLeft = -1;
            if (IsRace(d))
            {
                double tl = TimeLeft(d);
                float avgLap = c.T.AvgLap(d);
                if (d.mSessionDuration > 0 && tl >= 0 && avgLap > 0)
                {
                    double rest = Math.Max(0, tl - (1 - frac) * avgLap);
                    lapsLeft = (1 - frac) + Math.Ceiling(rest / avgLap) + Math.Max(0, d.mSessionAdditionalLaps);
                }
                else if (d.mLapsInEvent > 0) lapsLeft = Math.Max(0, d.mLapsInEvent - (pi.mLapsCompleted + frac));
            }
            double need = (lapsLeft >= 0 && avg > 0) ? lapsLeft * avg - fuel : double.NaN;
            float margin = c.Cfg.GetF(Key, "margem_voltas", 0.5f);
            if (!double.IsNaN(need)) need += margin * avg;

            // número principal: quantas voltas o combustível dá
            string big = lapsFuel >= 0 ? (approx ? "≈" : "") + lapsFuel.ToString("0.0", CultureInfo.InvariantCulture) : "-";
            Color lc = lapsFuel >= 0 && lapsFuel < 2 ? Theme.Orange : (approx ? Theme.Dim : Theme.Text);
            Theme.Txt(g, big, Theme.MB(34), lc, 13, 8, 120, 40, -1);
            Theme.Caption(g, "voltas", Theme.Faint, 13 + Theme.Measure(big, Theme.MB(34)) + 7, 22, 70, 18, -1);
            if (cap > 0) Theme.Txt(g, fuel.ToString("0.0", CultureInfo.InvariantCulture) + " L", Theme.M(14), Theme.Dim, W - 13 - 80, 16, 80, 22, 1);

            float lvl = Math.Max(0, Math.Min(1, d.mFuelLevel));
            Ui.Track(g, 13, 54, W - 26, 6, lvl, lvl > 0.2f ? Theme.Accent : Theme.Orange);

            string per = avg <= 0 ? "medindo o consumo" :
                         src == Tracker.FuelSource.Anterior ? avg.ToString("0.00", CultureInfo.InvariantCulture) + " L/volta (anterior)" :
                         (approx ? "≈" : "") + avg.ToString("0.00", CultureInfo.InvariantCulture) + " L por volta";
            Theme.Txt(g, per, Theme.S(13.5f), Theme.Dim, 13, 68, 150, 22, -1);
            if (!double.IsNaN(need))
            {
                bool more = need > 0;
                Theme.Txt(g, (more ? "faltam " : "sobra ") + Math.Abs(need).ToString("0.0", CultureInfo.InvariantCulture) + " L", Theme.SB(13.5f), more ? Theme.Orange : Theme.Green, W - 13 - 130, 68, 130, 22, 1);
            }
        }
    }
}
