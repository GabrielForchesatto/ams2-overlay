using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ DELTA + TEMPOS
    public sealed class DeltaPainter : Painter
    {
        const float W = 368, H0 = 150, IDEAL = 28;
        double lastDelta, lastTime = -1, trend;
        public DeltaPainter() : base("delta", "Delta e tempos", 0.40f, 0.04f) { Hz = 20; }
        bool ShowIdeal(Ctx c) { return c.Cfg.GetB(Key, "ideal", true); }
        public override SizeF Measure(Ctx c) { return new SizeF(W, H0 + (ShowIdeal(c) ? IDEAL : 0)); }

        // ---- tempo ideal: soma dos melhores setores da sessão, de voltas diferentes
        // Fontes: os melhores setores pessoais que o jogo informa e os setores fechados que o overlay viu (volta válida).
        // Um setor só conta quando o valor fica parado (o mesmo número lido de novo 0,3 s depois), para nunca pegar um
        // cronômetro em andamento. Vale o menor dos dois: os dois são tempos que você fez de verdade.
        readonly float[] bestSec = { -1, -1, -1 }, candSec = { -1, -1, -1 };
        readonly double[] candAt = { 0, 0, 0 };
        string idealKey;

        public override void Tick(Ctx c)
        {
            SharedMemory d = c.D;
            if (c.T == null) return;
            if (idealKey != c.T.SessionKey + "|" + c.T.CarKey) { idealKey = c.T.SessionKey + "|" + c.T.CarKey; for (int s = 0; s < 3; s++) { bestSec[s] = -1; candSec[s] = -1; } }
            float[] cur = { d.mCurrentSector1Time, d.mCurrentSector2Time, d.mCurrentSector3Time };
            for (int s = 0; s < 3; s++)
            {
                float v = cur[s];
                if (v < 5 || d.mLapInvalidated) { candSec[s] = -1; continue; }
                if (Math.Abs(v - candSec[s]) > 0.0005f) { candSec[s] = v; candAt[s] = c.Time; continue; }
                if (c.Time - candAt[s] >= 0.3 && (bestSec[s] < 0 || v < bestSec[s])) bestSec[s] = v;
            }
        }

        /// <summary>
        /// Cor do setor: 2 = roxo (o melhor da pista na sessão, de todos os carros), 1 = verde (seu melhor),
        /// 0 = amarelo (mais lento), -1 = setor ainda sem tempo.
        /// </summary>
        internal static int SectorColor(float cur, float myBest, float trackBest)
        {
            if (cur <= 0) return -1;
            if (trackBest > 0 && cur <= trackBest + 0.0005f) return 2;
            if (myBest > 0 && cur <= myBest + 0.0005f) return 1;
            return 0;
        }

        /// <summary>Tempo ideal (s) ou -1 enquanto falta algum setor.</summary>
        float Ideal(SharedMemory d)
        {
            float[] pb = { d.mPersonalFastestSector1Time, d.mPersonalFastestSector2Time, d.mPersonalFastestSector3Time };
            float sum = 0;
            for (int s = 0; s < 3; s++)
            {
                float b = bestSec[s];
                if (pb[s] > 0 && (b < 0 || pb[s] < b)) b = pb[s];
                if (b <= 0) return -1;
                sum += b;
            }
            return sum;
        }

        public override void Paint(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            float H = Measure(c).Height;
            Theme.Panel(g, W, H);
            float range = Math.Max(0.2f, c.Cfg.GetF(Key, "faixa_segundos", 2f));
            double dl = c.T.HasDelta ? c.T.Delta : 0;

            // tendência: ganhando ou perdendo tempo agora (média móvel da variação)
            if (c.T.HasDelta && lastTime >= 0 && c.Time > lastTime)
            {
                double rate = (dl - lastDelta) / (c.Time - lastTime);
                if (Math.Abs(rate) < 5) trend += (rate - trend) * 0.08;
            }
            lastDelta = dl; lastTime = c.Time;

            // número principal
            string ds = c.T.HasDelta ? (dl >= 0 ? "+" : "-") + Math.Abs(dl).ToString("0.000", CultureInfo.InvariantCulture) : "-.---";
            Color dc = !c.T.HasDelta ? Theme.Dim : (dl < 0 ? Theme.Green : Theme.Red);
            Theme.Txt(g, ds, Theme.MB(42), dc, 0, 6, W, 48, 0);
            if (c.T.HasDelta && Math.Abs(trend) > 0.01)
                Theme.Txt(g, trend < 0 ? "▼" : "▲", Theme.SB(14), trend < 0 ? Theme.Green : Theme.Red, W / 2 + 84, 12, 20, 36, 0);
            // v4.5: na volta de saída do box o jogo marca a volta como inválida; ali não mostra nada (pedido do autor, 02/12)
            if (!c.T.OutLap && d.mLapInvalidated) Theme.Chip(g, "INVÁLIDA", Theme.Red, Color.White, 13, 20, 74, 18);

            // barra centrada: ganho (verde) para a esquerda do centro, perda (vermelho) para a direita
            float bx = 14, bw = W - 28, by = 58, bh = 6, mid = bx + bw / 2;
            Theme.Round(g, Ui.TrackBg, bx, by, bw, bh, bh / 2);
            float len = (float)Math.Min(1, Math.Abs(dl) / range) * (bw / 2 - 1);
            if (c.T.HasDelta && len > 0.5f) Theme.Round(g, dl < 0 ? Theme.Green : Theme.Red, dl < 0 ? mid - len : mid, by, len, bh, bh / 2);
            Theme.Fill(g, Color.FromArgb(150, 255, 255, 255), mid - 0.5f, by - 3, 1, bh + 6);

            float best = d.mBestLapTime > 0 ? d.mBestLapTime : c.T.BestProfileTime;
            float pred = (c.T.HasDelta && c.T.BestProfileTime > 0) ? (float)(c.T.BestProfileTime + dl) : -1;
            string[] lbl = { "Atual", "Previsão", "Melhor" };
            float[] val = { d.mCurrentTime, pred, best };
            int[] al = { -1, 0, 1 };
            for (int k = 0; k < 3; k++)
            {
                Color col = Theme.Text;
                if (k == 1 && pred > 0 && best > 0 && pred < best) col = Theme.Green;
                if (k == 2 && best > 0 && d.mWorldFastestLapTime > 0 && Math.Abs(best - d.mWorldFastestLapTime) < 0.0005f) col = Theme.Purple;
                Theme.Caption(g, lbl[k], Theme.Faint, 14, 71, W - 28, 16, al[k]);
                Theme.Txt(g, Theme.LapTime(val[k]), k == 1 ? Theme.MB(15.5f) : Theme.M(15.5f), col, 14, 86, W - 28, 22, al[k]);
            }

            // setores: roxo = melhor de todos, verde = seu melhor, amarelo = mais lento
            float[] cur = { d.mCurrentSector1Time, d.mCurrentSector2Time, d.mCurrentSector3Time };
            float[] pb = { d.mPersonalFastestSector1Time, d.mPersonalFastestSector2Time, d.mPersonalFastestSector3Time };
            float[] ob = { TrackBestSector(d, 0), TrackBestSector(d, 1), TrackBestSector(d, 2) }; // roxo: melhor da pista
            float sw = (W - 28 - 12) / 3f;
            for (int s = 0; s < 3; s++)
            {
                float x = 14 + s * (sw + 6);
                Color bg = Color.FromArgb(18, 255, 255, 255), fg = Theme.Dim;
                int sc = SectorColor(cur[s], pb[s], ob[s]);
                if (sc == 2) { bg = Theme.WithAlpha(Theme.Purple, 60); fg = Color.FromArgb(222, 204, 255); }
                else if (sc == 1) { bg = Theme.WithAlpha(Theme.Green, 54); fg = Color.FromArgb(160, 236, 192); }
                else if (sc == 0) { bg = Theme.WithAlpha(Theme.Yellow, 48); fg = Color.FromArgb(255, 226, 150); }
                Theme.Round(g, bg, x, 115, sw, 24, 5);
                Theme.Txt(g, "S" + (s + 1) + (cur[s] > 0 ? "  " + Theme.SecTime(cur[s]) : ""), Theme.M(13.5f), fg, x, 115, sw, 25, 0);
            }

            if (!ShowIdeal(c)) return;
            float iy = H0 - 2;
            Theme.Fill(g, Color.FromArgb(20, 255, 255, 255), 14, iy, W - 28, 1);
            Theme.Caption(g, "Ideal (melhores setores)", Theme.Faint, 14, iy + 2, 200, IDEAL - 4, -1);
            float ideal = Ideal(d);
            string diff = ideal > 0 && best > 0 ? "-" + Math.Max(0, best - ideal).ToString("0.000", CultureInfo.InvariantCulture) : "";
            float dw = diff.Length > 0 ? Theme.Measure(diff, Theme.M(13.5f)) + 10 : 0;
            if (dw > 0) Theme.Txt(g, diff, Theme.M(13.5f), Theme.Dim, W - 14 - dw + 10, iy + 2, dw - 10, IDEAL - 4, 1);
            Theme.Txt(g, Theme.LapTime(ideal), Theme.MB(15.5f), ideal > 0 ? Theme.Purple : Theme.Dim, 14, iy + 2, W - 28 - dw, IDEAL - 4, 1);
        }
    }
}
