using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ PAINEL DE PÁGINAS (v4.0)
    /// <summary>
    /// Um painel só, com páginas trocadas por atalho (teclado, botão ou d-pad do volante): relativo, tempos, pneus,
    /// combustível, pista e estratégia. Inspirado no painel multifunção dos simuladores de endurance, no visual 2.0.
    /// A página e os ajustes ficam no overlay.ini ([paginas]). A memória do AMS2 é só leitura: a página Estratégia
    /// calcula, mas a parada continua sendo configurada no menu do jogo.
    /// </summary>
    public sealed class MfdPainter : Painter
    {
        const float W = 340, HEAD = 28, BODY = 190, H = HEAD + BODY + 4, PX = 12;
        public static readonly string[] AllPages = { "relativo", "tempos", "pneus", "combustivel", "pista", "estrategia" };
        static readonly string[] Titles = { "Relativo", "Tempos", "Pneus", "Combustível", "Pista", "Estratégia" };
        const string Sec = "paginas";
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static readonly Color Line = Color.FromArgb(22, 255, 255, 255), Knock = Color.FromArgb(255, 14, 16, 21);

        public MfdPainter() : base(Sec, "Painel de páginas", 0.015f, 0.60f) { Hz = 10; }
        public override SizeF Measure(Ctx c) { return new SizeF(W, H); }

        /// <summary>Páginas ligadas, na ordem do ini (paginas.lista); vazio ou inválido = todas.</summary>
        static List<int> Pages(Config cfg)
        {
            List<int> r = new List<int>();
            foreach (string t in cfg.Get(Sec, "lista", string.Join(",", AllPages)).Split(','))
            {
                int k = Array.IndexOf(AllPages, t.Trim().ToLowerInvariant());
                if (k >= 0 && !r.Contains(k)) r.Add(k);
            }
            if (r.Count == 0) for (int k = 0; k < AllPages.Length; k++) r.Add(k);
            return r;
        }

        static int Current(Config cfg, List<int> pages)
        {
            int k = Array.IndexOf(AllPages, cfg.Get(Sec, "pagina", AllPages[0]).Trim().ToLowerInvariant());
            return pages.Contains(k) ? k : pages[0];
        }

        /// <summary>Atalhos: dPage = +1 / -1 troca de página; dV = -1 (cima) / +1 (baixo) ajusta o que a página permite.</summary>
        public static void Nav(Config cfg, int dPage, int dV)
        {
            List<int> pages = Pages(cfg);
            int cur = Current(cfg, pages);
            if (dPage != 0)
            {
                int at = pages.IndexOf(cur);
                at = ((at + dPage) % pages.Count + pages.Count) % pages.Count;
                cfg.Set(Sec, "pagina", AllPages[pages[at]]);
            }
            if (dV != 0)
            {
                if (AllPages[cur] == "tempos") cfg.Set(Sec, "tempos_delta", !cfg.GetB(Sec, "tempos_delta", true));
                else if (AllPages[cur] == "estrategia") cfg.Set(Sec, "meta_voltas", Math.Max(0, Math.Min(5, cfg.GetI(Sec, "meta_voltas", 1) - dV)));
            }
        }

        public override void Paint(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            Theme.Panel(g, W, H);
            List<int> pages = Pages(c.Cfg);
            int cur = Current(c.Cfg, pages);
            Hz = cur <= 1 ? 10 : 5; // relativo e tempos mudam rápido; as outras páginas, devagar (menos CPU)
            Theme.Txt(g, Titles[cur], Theme.SB(14.5f), Theme.Text, PX, 0, 150, HEAD, -1);
            float ix = W - PX - pages.Count * 22 + 6;
            foreach (int k in pages) { Icon(g, k, ix, 6, k == cur ? Theme.Accent : Theme.Faint); ix += 22; }
            Theme.Fill(g, Line, 0, HEAD - 1, W, 1);

            int p = d.Player;
            if (p < 0 || !d.mParticipantInfo[p].mIsActive) { Theme.Txt(g, "aguardando dados", Theme.S(13), Theme.Dim, 0, HEAD, W, BODY, 0); return; }
            switch (AllPages[cur])
            {
                case "relativo": Relative(g, c); break;
                case "tempos": Timing(g, c); break;
                case "pneus": Tyres(g, c); break;
                case "combustivel": Fuel(g, c); break;
                case "pista": TrackInfo(g, c); break;
                default: Strategy(g, c); break;
            }
        }

        // ---- ícones (16 x 16), só com formas simples
        static void Icon(Graphics g, int page, float x, float y, Color col)
        {
            switch (page)
            {
                case 0: // relativo: três linhas
                    Theme.Round(g, col, x + 1, y + 2, 14, 3, 1.5f); Theme.Round(g, col, x + 1, y + 6.5f, 14, 3, 1.5f); Theme.Round(g, col, x + 1, y + 11, 14, 3, 1.5f); break;
                case 1: // tempos: cronômetro
                    Theme.Fill(g, col, x + 6, y, 4, 2); Theme.Ellipse(g, col, x + 1, y + 2, 14, 14); Theme.Ellipse(g, Knock, x + 3, y + 4, 10, 10);
                    Theme.Fill(g, col, x + 7.2f, y + 5.5f, 1.6f, 4.5f); break;
                case 2: // pneus: roda
                    Theme.Ellipse(g, col, x + 1, y + 1, 14, 14); Theme.Ellipse(g, Knock, x + 5, y + 5, 6, 6); break;
                case 3: // combustível: bomba
                    Theme.Round(g, col, x + 2, y + 2, 8, 13, 1.5f); Theme.Fill(g, Knock, x + 4, y + 4, 4, 3); Theme.Fill(g, col, x + 11.5f, y + 5, 2, 8); break;
                case 4: // pista: nuvem
                    Theme.Ellipse(g, col, x + 1, y + 7, 8, 8); Theme.Ellipse(g, col, x + 5, y + 3, 9, 9); Theme.Ellipse(g, col, x + 9, y + 8, 6, 6); Theme.Fill(g, col, x + 5, y + 11, 8, 4); break;
                default: // estratégia: placa de box
                    Theme.Round(g, col, x + 1, y + 1, 14, 14, 3); Theme.Txt(g, "P", Theme.SB(11), Knock, x + 1, y + 1, 14, 14, 0); break;
            }
        }

        // ---- peças
        static void Sep(Graphics g, float y) { Theme.Fill(g, Line, PX, y, W - PX * 2, 1); }

        /// <summary>Linha "rótulo ........ valor".</summary>
        static void Row(Graphics g, float y, float h, string label, string val, Color vc, bool bold)
        {
            Theme.Txt(g, label, Theme.S(13.5f), Theme.Dim, PX, y, 170, h, -1);
            Theme.Txt(g, val, bold ? Theme.SB(14.5f) : Theme.S(14.5f), vc, PX + 120, y, W - PX * 2 - 120, h, 1);
        }

        static string L(double v) { return v.ToString("0.0", CI) + " L"; }

        /// <summary>Voltas que faltam para o fim da corrida (do ponto de vista do jogador), ou -1.</summary>
        static double LapsLeft(Ctx c, float avgLap)
        {
            SharedMemory d = c.D;
            if (!IsRace(d)) return -1;
            ParticipantInfo pi = d.mParticipantInfo[d.Player];
            float frac = d.mTrackLength > 0 ? pi.mCurrentLapDistance / d.mTrackLength : 0;
            double tl = TimeLeft(d);
            if (d.mSessionDuration > 0 && tl >= 0 && avgLap > 0)
            {
                double rest = Math.Max(0, tl - (1 - frac) * avgLap);
                return (1 - frac) + Math.Ceiling(rest / avgLap) + Math.Max(0, d.mSessionAdditionalLaps);
            }
            if (d.mLapsInEvent > 0) return Math.Max(0, d.mLapsInEvent - (pi.mLapsCompleted + frac));
            return -1;
        }

        // ---- 1. RELATIVO: três à frente, você, três atrás
        struct Rel { public int I; public double Gap; public bool Est; }

        void Relative(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            int p = d.Player;
            const float R = 27; const int N = 3;
            List<Rel> ahead = new List<Rel>(), behind = new List<Rel>();
            int cnt = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < cnt; i++)
            {
                if (i == p || !d.mParticipantInfo[i].mIsActive || d.mPitModes[i] == SM.PIT_IN_GARAGE) continue;
                uint rs = d.mRaceStates[i];
                if (rs == SM.RACESTATE_DNF || rs == SM.RACESTATE_RETIRED || rs == SM.RACESTATE_DISQUALIFIED) continue;
                Rel it; it.I = i; it.Gap = c.T.RelGap(d, p, i, out it.Est);
                if (it.Gap > 0) ahead.Add(it); else behind.Add(it);
            }
            ahead.Sort((a, b) => a.Gap.CompareTo(b.Gap));
            behind.Sort((a, b) => b.Gap.CompareTo(a.Gap));
            bool race = IsRace(d);
            float y0 = HEAD + 1;
            RelRow(g, d, y0 + N * R, R, p, 0, false, true, race);
            for (int k = 0; k < N && k < ahead.Count; k++) RelRow(g, d, y0 + (N - 1 - k) * R, R, ahead[k].I, ahead[k].Gap, ahead[k].Est, false, race);
            for (int k = 0; k < N && k < behind.Count; k++) RelRow(g, d, y0 + (N + 1 + k) * R, R, behind[k].I, behind[k].Gap, behind[k].Est, false, race);
        }

        static void RelRow(Graphics g, SharedMemory d, float y, float R, int i, double gap, bool est, bool me, bool race)
        {
            ParticipantInfo pi = d.mParticipantInfo[i];
            if (me) Theme.Round(g, Theme.Accent, 4, y + 1, W - 8, R - 2, 6);
            int lapRel = race && !me ? LapDiff(d, i) : 0;
            Color tx = me ? Theme.Ink : (lapRel > 0 ? Theme.Ahead : (lapRel < 0 ? Theme.Behind : Theme.Text));
            Theme.Round(g, me ? Ui.MePill : Ui.PillBg, PX, y + 4, 28, R - 8, 5);
            Theme.Txt(g, pi.mRacePosition > 0 ? pi.mRacePosition.ToString(CI) : "-", Theme.MB(13.5f), me ? Theme.Ink : Theme.Text, PX, y + 4, 28, R - 7, 0);
            Theme.Round(g, me ? Theme.Ink : Theme.ClassColor(d.CarClass(i)), PX + 34, y + 6, 3, R - 12, 1.5f);
            float right = W - PX - 56;
            if (!me && InPit(d.mPitModes[i])) { Theme.Chip(g, "BOX", Theme.Yellow, Color.FromArgb(36, 26, 0), right - 36, y + 5.5f, 36, 16); right -= 42; }
            Theme.Txt(g, d.Name(i), me ? Theme.SB(15) : Theme.S(15), tx, PX + 44, y, right - PX - 46, R, -1);
            if (me) return;
            string gs = Math.Abs(gap).ToString(Math.Abs(gap) < 100 ? "0.0" : "0", CI);
            Theme.Txt(g, (gap > 0 ? "-" : "+") + gs, Theme.M(15), est ? Theme.Dim : tx, W - PX - 60, y, 60, R, 1);
        }

        // ---- 2. TEMPOS: setores da volta atual contra o seu melhor e o melhor da sessão (cima/baixo: delta ou tempos)
        void Timing(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            const float R = 31, LBL = 96;
            bool delta = c.Cfg.GetB(Sec, "tempos_delta", true);
            float cw = (W - PX * 2 - LBL) / 3f, y = HEAD + 2;
            float[] cur = { d.mCurrentSector1Time, d.mCurrentSector2Time, d.mCurrentSector3Time };
            float[] pb = { d.mPersonalFastestSector1Time, d.mPersonalFastestSector2Time, d.mPersonalFastestSector3Time };
            float[] ob = { TrackBestSector(d, 0), TrackBestSector(d, 1), TrackBestSector(d, 2) }; // "Sessão" = melhor da pista

            Theme.Txt(g, "▴▾ " + (delta ? "Delta" : "Tempos"), Theme.S(12.5f), Theme.Faint, PX, y, LBL + 20, R, -1);
            for (int s = 0; s < 3; s++) Theme.Txt(g, "S" + (s + 1), Theme.S(12.5f), Theme.Faint, PX + LBL + s * cw, y, cw, R, 1);
            y += R; Sep(g, y);
            Theme.Txt(g, "Atual", Theme.SB(14), Theme.Text, PX, y, LBL, R, -1);
            for (int s = 0; s < 3; s++) Theme.Txt(g, cur[s] > 0 ? Theme.SecTime(cur[s]) : "-", Theme.M(14), Theme.Text, PX + LBL + s * cw, y, cw, R, 1);
            string[] names = { "Meu melhor", "Sessão" };
            float[][] refs = { pb, ob };
            for (int r = 0; r < 2; r++)
            {
                y += R; Sep(g, y);
                Theme.Txt(g, names[r], Theme.S(14), Theme.Dim, PX, y, LBL, R, -1);
                for (int s = 0; s < 3; s++)
                {
                    float v = refs[r][s];
                    string t = "-"; Color col = Theme.Dim;
                    if (v > 0 && delta && cur[s] > 0)
                    {
                        float df = cur[s] - v;
                        t = (df <= 0 ? "-" : "+") + Math.Abs(df).ToString("0.000", CI);
                        col = df <= 0.0005f ? (r == 1 ? Theme.Purple : Theme.Green) : Theme.Orange;
                    }
                    else if (v > 0 && !delta) { t = Theme.SecTime(v); col = Theme.Text; }
                    Theme.Txt(g, t, Theme.M(14), col, PX + LBL + s * cw, y, cw, R, 1);
                }
            }
            y += R; Sep(g, y);
            string ds = c.T.HasDelta ? (c.T.Delta >= 0 ? "+" : "-") + Math.Abs(c.T.Delta).ToString("0.000", CI) : "-";
            Row(g, y, R, "Delta para a melhor", ds, !c.T.HasDelta ? Theme.Dim : (c.T.Delta < 0 ? Theme.Green : Theme.Red), true);
            y += R; Sep(g, y);
            float best = d.mBestLapTime > 0 ? d.mBestLapTime : c.T.BestProfileTime;
            float ideal = pb[0] > 0 && pb[1] > 0 && pb[2] > 0 ? pb[0] + pb[1] + pb[2] : -1;
            Theme.Txt(g, "Melhor / ideal", Theme.S(13.5f), Theme.Dim, PX, y, 110, R, -1);
            float iw = ideal > 0 ? Theme.Measure(Theme.LapTime(ideal), Theme.M(14)) + 4 : 14;
            Theme.Txt(g, ideal > 0 ? Theme.LapTime(ideal) : "-", Theme.M(14), ideal > 0 ? Theme.Purple : Theme.Dim, W - PX - iw, y, iw, R, 1);
            Theme.Txt(g, (best > 0 ? Theme.LapTime(best) : "-") + "  /", Theme.M(14), Theme.Text, PX + 100, y, W - PX * 2 - 100 - iw - 4, R, 1);
        }

        // ---- 3. PNEUS: vida, temperatura, pressão e freio de cada roda
        void Tyres(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            float lo = c.Cfg.GetF("pneus", "temp_ideal_min", 75), hi = c.Cfg.GetF("pneus", "temp_ideal_max", 100);
            string unit = c.Cfg.Get("pneus", "pressao", "psi").ToLowerInvariant();
            string[] nm = { "DE", "DD", "TE", "TD" };
            float bw = (W - PX * 2 - 6) / 2f, bh = 74;
            for (int k = 0; k < 4; k++)
            {
                float x = PX + (k % 2) * (bw + 6), y = HEAD + 5 + (k / 2) * (bh + 5);
                Ui.Cell(g, x, y, bw, bh);
                float rem = Math.Max(0, Math.Min(1, 1 - d.mTyreWear[k]));
                Theme.Txt(g, ((int)Math.Round(rem * 100)).ToString(CI) + "%", Theme.MB(21), rem < 0.3f ? Theme.Orange : Theme.Text, x + 9, y + 3, 80, 28, -1);
                Theme.Txt(g, nm[k], Theme.S(12), Theme.Faint, x + bw - 36, y + 6, 28, 18, 1);
                float[] t = { d.mTyreTempLeft[k], d.mTyreTempCenter[k], d.mTyreTempRight[k] };
                float avg = (t[0] <= 0 && t[1] <= 0 && t[2] <= 0) ? d.mTyreTemp[k] : (t[0] + t[1] + t[2]) / 3f;
                Theme.Txt(g, avg > 0 ? ((int)Math.Round(avg)).ToString(CI) + "°C" : "-", Theme.SB(14), avg > 0 ? Theme.Heat(avg, lo, hi) : Theme.Dim, x + 9, y + 30, 70, 20, -1);
                float bt = d.mBrakeTempCelsius[k];
                Theme.Txt(g, bt > 0 ? "freio " + ((int)Math.Round(bt)).ToString(CI) + "°" : "", Theme.S(12), Theme.Dim, x + 70, y + 31, bw - 79, 19, 1);
                Theme.Txt(g, Pressure(d.mAirPressure[k], unit), Theme.S(12), Theme.Dim, x + 9, y + 51, bw - 18, 18, -1);
                Ui.Track(g, x + bw - 62, y + 58, 53, 4, rem, rem < 0.3f ? Theme.Orange : Color.FromArgb(235, 255, 255, 255));
            }
            float ry = HEAD + 5 + 2 * (bh + 5);
            string comp = d.Compound(0);
            Row(g, ry, BODY - (ry - HEAD) - 2, "Composto", string.IsNullOrEmpty(comp) ? "-" : comp, Theme.Text, false);
        }

        static string Pressure(float v, string unit)
        {
            if (v <= 0) return "-";
            float psi = v < 8 ? v * 14.5038f : (v > 80 ? v / 6.89476f : v); // bar, kPa ou psi
            if (unit == "bar") return (psi / 14.5038f).ToString("0.00", CI) + " bar";
            if (unit == "kpa") return ((int)Math.Round(psi * 6.89476f)).ToString(CI) + " kPa";
            return psi.ToString("0.0", CI) + " psi";
        }

        // ---- 4. COMBUSTÍVEL
        void Fuel(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            const float R = 31, LBL = 92;
            float cap = d.mFuelCapacity, fuel = d.mFuelLevel * cap;
            Tracker.FuelSource src; float avg = c.T.FuelEstimate(out src);
            float avgLap = c.T.AvgLap(d);
            float y = HEAD + 2;
            Theme.Txt(g, "No tanque", Theme.S(13.5f), Theme.Dim, PX, y, 100, R, -1);
            Theme.Txt(g, L(fuel), Theme.MB(18), Theme.Text, PX + 100, y, W - PX * 2 - 100, R, 1);
            float lvl = Math.Max(0, Math.Min(1, d.mFuelLevel));
            Ui.Track(g, PX + 84, y + 13, 110, 5, lvl, lvl > 0.2f ? Theme.Accent : Theme.Orange);
            y += R; Sep(g, y);
            float cw = (W - PX * 2 - LBL) / 3f;
            string[] hd = { "Voltas", "Tempo", "Por volta" };
            for (int k = 0; k < 3; k++) Theme.Txt(g, hd[k], Theme.S(12.5f), Theme.Faint, PX + LBL + k * cw, y, cw, R - 6, 1);
            y += R - 6; Sep(g, y);
            string lbl = src == Tracker.FuelSource.Parcial ? "≈ Estimado" : (src == Tracker.FuelSource.Anterior ? "Anterior" : "Média");
            FuelLine(g, y, R, LBL, cw, lbl, fuel, avg, avgLap, src == Tracker.FuelSource.Medido ? Theme.Text : Theme.Dim);
            y += R; Sep(g, y);
            float last = c.T.FuelPerLap.Count > 0 ? c.T.FuelPerLap[c.T.FuelPerLap.Count - 1] : -1;
            FuelLine(g, y, R, LBL, cw, "Última volta", fuel, last, avgLap, Theme.Text);
            y += R; Sep(g, y);
            double lapsLeft = LapsLeft(c, avgLap);
            float margin = c.Cfg.GetF("combustivel", "margem_voltas", 0.5f);
            if (lapsLeft >= 0 && avg > 0)
            {
                double need = lapsLeft * avg - fuel + margin * avg;
                Row(g, y, R, "Até o fim (" + lapsLeft.ToString("0.0", CI) + " voltas)", (need > 0 ? "faltam " : "sobra ") + L(Math.Abs(need)), need > 0 ? Theme.Orange : Theme.Green, true);
            }
            else Row(g, y, R, "Até o fim", avg > 0 ? "só na corrida" : "medindo o consumo", Theme.Dim, false);
            y += R; Sep(g, y);
            Row(g, y, BODY - (y - HEAD) - 2, "Tanque cheio", cap > 0 && avg > 0 ? (cap / avg).ToString("0.0", CI) + " voltas  ·  " + L(cap) : (cap > 0 ? L(cap) : "-"), Theme.Dim, false);
        }

        static void FuelLine(Graphics g, float y, float R, float LBL, float cw, string label, float fuel, float per, float avgLap, Color col)
        {
            Theme.Txt(g, label, Theme.S(13.5f), Theme.Dim, PX, y, LBL + 10, R, -1);
            string laps = "-", time = "-", pl = "-";
            if (per > 0)
            {
                float n = fuel / per;
                laps = n.ToString("0.0", CI);
                if (avgLap > 0) time = ((int)Math.Round(n * avgLap / 60)).ToString(CI) + " min";
                pl = per.ToString("0.00", CI) + " L";
            }
            Theme.Txt(g, laps, Theme.MB(14.5f), col, PX + LBL, y, cw, R, 1);
            Theme.Txt(g, time, Theme.M(14), col, PX + LBL + cw, y, cw, R, 1);
            Theme.Txt(g, pl, Theme.M(14), col, PX + LBL + cw * 2, y, cw, R, 1);
        }

        // ---- 5. PISTA: clima e punições
        void TrackInfo(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            const float R = 31;
            float y = HEAD + 2;
            float rain = Math.Max(0, Math.Min(1, d.mRainDensity));
            Row(g, y, R, "Clima", rain > 0.02f ? "Chuva " + ((int)Math.Round(rain * 100)).ToString(CI) + "%" : "Seco", rain > 0.02f ? Theme.Blue : Theme.Text, false);
            y += R; Sep(g, y);
            Row(g, y, R, "Ar / asfalto", ((int)Math.Round(d.mAmbientTemperature)).ToString(CI) + "°C  /  " + ((int)Math.Round(d.mTrackTemperature)).ToString(CI) + "°C", Theme.Text, false);
            y += R; Sep(g, y);
            Row(g, y, R, "Vento", ((int)Math.Round(Math.Max(0, d.mWindSpeed) * 3.6f)).ToString(CI) + " km/h", Theme.Text, false); // o jogo publica em m/s
            y += R; Sep(g, y);
            string prog = Progress(d);
            Row(g, y, R, SessionLabel(d.mSessionState), prog.Length > 0 ? prog : "-", Theme.Text, false);
            y += R; Sep(g, y);
            PenaltyTracker.Car pc = c.T.Pen.Get(d.Name(d.Player));
            int inv = pc != null ? pc.Invalid : 0;
            Row(g, y, R, "Voltas inválidas", inv.ToString(CI), inv > 0 ? Theme.Yellow : Theme.Text, false);
            y += R; Sep(g, y);
            string pen = "nenhuma"; Color pcol = Theme.Dim;
            if (pc != null)
            {
                if (pc.Dsq) { pen = "Desclassificado"; pcol = Theme.Red; }
                else if (pc.Pending.Length > 0) { pen = pc.Pending == "DT" ? "Drive-through" : (pc.Pending == "SG" ? "Stop & go" : pc.Pending); pcol = Theme.Orange; }
                else if (pc.Warned) { pen = "Advertência"; pcol = Theme.Yellow; }
            }
            Row(g, y, BODY - (y - HEAD) - 2, "Punição", pen, pcol, pcol != Theme.Dim);
        }

        static string SessionLabel(uint s)
        {
            switch (s)
            {
                case SM.SESSION_PRACTICE: return "Treino";
                case SM.SESSION_TEST: return "Teste";
                case SM.SESSION_QUALIFY: return "Classificação";
                case SM.SESSION_FORMATION_LAP: return "Apresentação";
                case SM.SESSION_RACE: return "Corrida";
                default: return "Sessão";
            }
        }

        // ---- 6. ESTRATÉGIA: até quando dá, quanto economizar e quanto abastecer (cima/baixo: meta de economia)
        void Strategy(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            const float R = 31;
            float cap = d.mFuelCapacity, fuel = d.mFuelLevel * cap;
            Tracker.FuelSource src; float avg = c.T.FuelEstimate(out src);
            float avgLap = c.T.AvgLap(d);
            double lapsLeft = LapsLeft(c, avgLap);
            ParticipantInfo pi = d.mParticipantInfo[d.Player];
            float frac = d.mTrackLength > 0 ? pi.mCurrentLapDistance / d.mTrackLength : 0;
            float lapsFuel = avg > 0 ? fuel / avg : -1;
            int goal = Math.Max(0, Math.Min(5, c.Cfg.GetI(Sec, "meta_voltas", 1)));
            float margin = c.Cfg.GetF("combustivel", "margem_voltas", 0.5f);
            string ap = src == Tracker.FuelSource.Medido || src == Tracker.FuelSource.Nenhum ? "" : "≈";
            float y = HEAD + 2;

            Row(g, y, R, "Voltas até o fim", lapsLeft >= 0 ? lapsLeft.ToString("0.0", CI) : "só na corrida", lapsLeft >= 0 ? Theme.Text : Theme.Dim, false);
            y += R; Sep(g, y);
            Row(g, y, R, "O tanque dá para", lapsFuel >= 0 ? ap + lapsFuel.ToString("0.0", CI) + " voltas" : "medindo o consumo", lapsFuel >= 0 ? Theme.Text : Theme.Dim, false);
            y += R; Sep(g, y);
            bool enough = lapsFuel >= 0 && lapsLeft >= 0 && lapsFuel >= lapsLeft + margin;
            string stop = "-"; Color sc = Theme.Dim;
            if (enough) { stop = "não precisa"; sc = Theme.Green; }
            else if (lapsFuel >= 0)
            {
                // última volta que dá para completar com o que há no tanque (contada como o jogo conta: volta em andamento = completas + 1)
                int lastLap = (int)pi.mLapsCompleted + (int)Math.Floor(frac + lapsFuel);
                stop = "até a volta " + Math.Max(lastLap, (int)pi.mLapsCompleted + 1).ToString(CI);
                sc = lapsFuel < 2 ? Theme.Orange : Theme.Text;
            }
            Row(g, y, R, "Parada", stop, sc, true);
            y += R;
            // linha ajustável: meta de economia
            Theme.Round(g, Theme.WithAlpha(Theme.Accent, 46), 4, y + 1, W - 8, R - 2, 6);
            Theme.Txt(g, "▴▾ Meta de economia", Theme.S(13.5f), Theme.Text, PX, y, 180, R, -1);
            Theme.Txt(g, "+" + goal.ToString(CI) + (goal == 1 ? " volta" : " voltas"), Theme.SB(14.5f), Theme.Text, PX + 150, y, W - PX * 2 - 150, R, 1);
            y += R;
            string max = "-";
            if (lapsFuel >= 0) max = (fuel / (lapsFuel + goal)).ToString("0.00", CI) + " L por volta";
            Row(g, y, R, "Gastar no máximo", max, lapsFuel >= 0 ? Theme.Text : Theme.Dim, false);
            y += R; Sep(g, y);
            string add = "-"; Color ac = Theme.Dim;
            if (lapsLeft >= 0 && avg > 0)
            {
                double need = lapsLeft * avg - fuel + margin * avg;
                if (need <= 0) { add = "nada"; ac = Theme.Green; }
                else { add = L(Math.Min(need, cap > 0 ? cap : need)) + (cap > 0 && need > cap ? " (tanque cheio)" : ""); ac = Theme.Text; }
            }
            Row(g, y, BODY - (y - HEAD) - 2, "Abastecer na parada", add, ac, true);
        }
    }
}
