using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ CLASSIFICAÇÃO
    public sealed class StandingsPainter : Painter
    {
        const float W0 = 520, CAP = 26, SKIP = 14, PADB = 5;
        const float XPOS = 12, XCHG = 44, XBAR = 70, XNAME = 81, RGAP0 = 344, RLAST0 = 426, RBEST0 = 508;
        // mais largura vai toda para a coluna do nome; as colunas de tempo andam junto com a borda direita
        float W = W0, RGAP = RGAP0, RLAST = RLAST0, RBEST = RBEST0;
        public override bool CanWiden { get { return true; } }
        /// <summary>v5.8: coluna Pun., com a punição de agora de cada piloto (opção "punicoes", ligada por padrão).</summary>
        internal const float PUN = 58;
        /// <summary>x para o widget, já com a coluna Pun., caber na tela: só recua quem cabia antes dela e passaria da borda.</summary>
        internal static int KeepOnScreen(int x, int left, int right, float scale, float wm)
        {
            float before = x + W0 * wm * scale, after = x + (W0 + PUN) * wm * scale;
            return before <= right + 1 && after > right ? Math.Max(left, (int)Math.Floor(x - (after - right))) : x;
        }
        static bool Pens(Ctx c) { return c.Cfg.GetB("classificacao", "punicoes", true); }
        void Dims(Ctx c) { W = (W0 + (Pens(c) ? PUN : 0)) * Wm(c); float extra = W - W0; RGAP = RGAP0 + extra; RLAST = RLAST0 + extra; RBEST = RBEST0 + extra; }
        public StandingsPainter() : base("classificacao", "Classificação", 0.012f, 0.18f) { Hz = 4; }
        int MaxRows(Ctx c) { return Math.Max(5, Math.Min(40, c.Cfg.GetI(Key, "linhas", 14))); }

        // posição de largada (para mostrar posições ganhas/perdidas)
        readonly Dictionary<string, uint> startPos = new Dictionary<string, uint>();
        string startKey;
        bool startOpen;

        static List<int> Order(SharedMemory d)
        {
            List<int> l = new List<int>();
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < n; i++) if (d.mParticipantInfo[i].mIsActive && d.mParticipantInfo[i].mRacePosition > 0) l.Add(i);
            l.Sort((a, b) => d.mParticipantInfo[a].mRacePosition.CompareTo(d.mParticipantInfo[b].mRacePosition));
            return l;
        }

        /// <summary>
        /// Linhas mostradas. Compacta (padrão): pódio + dois à frente, você e dois atrás. Senão, até "linhas" pilotos.
        /// breakAt = índice (na lista mostrada) onde há um salto de posições.
        /// </summary>
        List<int> Show(Ctx c, List<int> all, out int breakAt)
        {
            breakAt = -1;
            List<int> show = new List<int>();
            int max = c.Cfg.GetB(Key, "compacta", true) ? 8 : MaxRows(c);
            if (all.Count <= max) { show.AddRange(all); return show; }
            const int topN = 3;
            int rest = max - topN;
            for (int k = 0; k < topN; k++) show.Add(all[k]);
            int pi = Math.Max(0, all.IndexOf(c.D.Player));
            int start = Math.Max(topN, Math.Min(all.Count - rest, pi - rest / 2));
            if (start > topN) breakAt = topN;
            for (int k = start; k < start + rest; k++) show.Add(all[k]);
            return show;
        }

        public override void Tick(Ctx c)
        {
            SharedMemory d = c.D;
            if (c.T == null) return;
            if (startKey != c.T.SessionKey) { startKey = c.T.SessionKey; startPos.Clear(); startOpen = true; }
            if (!IsRace(d) || !startOpen) return;
            // Grava o grid enquanto ninguém completou a primeira volta; depois fecha.
            List<int> all = Order(d);
            if (all.Count == 0) return;
            if (d.mParticipantInfo[all[0]].mLapsCompleted >= 1) { startOpen = false; return; }
            if (d.mRaceState == SM.RACESTATE_RACING && startPos.Count > 0) return; // grid já gravado antes da largada
            foreach (int i in all) startPos[d.Name(i)] = d.mParticipantInfo[i].mRacePosition;
        }

        public override SizeF Measure(Ctx c)
        {
            Dims(c);
            int br;
            int rows = Math.Max(1, Show(c, Order(c.D), out br).Count);
            return new SizeF(W, CAP + rows * Ui.RH + (br >= 0 ? SKIP : 0) + PADB);
        }

        public override void Paint(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            Dims(c);
            List<int> all = Order(d);
            int br;
            List<int> show = Show(c, all, out br);
            float h = CAP + Math.Max(1, show.Count) * Ui.RH + (br >= 0 ? SKIP : 0) + PADB;
            Theme.Panel(g, W, h);
            int p = d.Player;
            bool race = IsRace(d);
            bool interval = c.Cfg.Get(Key, "gap", "lider").ToLowerInvariant().StartsWith("int");
            Theme.Caption(g, "Pos", Theme.Faint, XPOS, 3, 30, CAP, -1);
            Theme.Caption(g, "Piloto", Theme.Faint, XNAME, 3, 120, CAP, -1);
            bool pens = Pens(c);
            float xPun = RGAP - 62 - PUN; // coluna Pun., encostada na do gap
            if (pens) Theme.Caption(g, "Pun.", Theme.Faint, xPun, 3, PUN, CAP, 0);
            Theme.Caption(g, race ? (interval ? "Int." : "Gap") : "Dif.", Theme.Faint, RGAP - 62, 3, 62, CAP, 1);
            Theme.Caption(g, "Ultima", Theme.Faint, RLAST - 76, 3, 76, CAP, 1);
            Theme.Caption(g, "Melhor", Theme.Faint, RBEST - 76, 3, 76, CAP, 1);

            float bestOverall = -1;
            foreach (int i in all) { float b = d.mFastestLapTimes[i]; if (b > 0 && (bestOverall < 0 || b < bestOverall)) bestOverall = b; }
            int leader = all.Count > 0 ? all[0] : -1;
            float y = CAP;
            for (int r = 0; r < show.Count; r++)
            {
                if (r == br)
                {
                    for (int k = -1; k <= 1; k++) Theme.Ellipse(g, Theme.Faint, W / 2 + k * 9 - 1.5f, y + SKIP / 2 - 1.5f, 3, 3);
                    y += SKIP;
                }
                int i = show[r];
                bool me = i == p;
                if (me) Ui.MeRow(g, W, y);
                Color tx = me ? Theme.Ink : Theme.Text, dim = me ? Theme.Ink : Theme.Dim;
                ParticipantInfo pi = d.mParticipantInfo[i];
                Ui.Pos(g, pi.mRacePosition, me, pi.mRacePosition == 1, XPOS, y);

                uint sp;
                if (race && startPos.TryGetValue(d.Name(i), out sp) && sp > 0 && pi.mRacePosition > 0)
                {
                    int gain = (int)sp - (int)pi.mRacePosition;
                    if (gain != 0) Theme.Txt(g, (gain > 0 ? "▲" : "▼") + Math.Abs(gain), Theme.MB(12), me ? Theme.Ink : (gain > 0 ? Theme.Green : Theme.Red), XCHG - 2, y, 28, Ui.RH, 0);
                }
                Ui.ClassBar(g, me ? Theme.Ink : Theme.ClassColor(d.CarClass(i)), XBAR, y);

                PenaltyTracker.Car pc = pens && c.T != null ? c.T.Pen.Get(d.Name(i)) : null;
                if (pc != null && pc.Tag.Length > 0)
                {
                    // as mesmas cores da TV; o DSQ é preto, então leva contorno para aparecer no fundo escuro
                    Color tb, tf; TvPenaltyPainter.Colors(pc.Tag, out tb, out tf);
                    float tw = Theme.Measure(pc.Tag, Theme.SB(12)) + 12, tx0 = xPun + (PUN - tw) / 2, ty = y + (Ui.RH - 17) / 2f;
                    if (pc.Dsq) Theme.Round(g, Color.FromArgb(120, 255, 255, 255), tx0 - 1, ty - 1, tw + 2, 19, 4);
                    Theme.Chip(g, pc.Tag, tb, tf, tx0, ty, tw, 17);
                }
                float nameEnd = pens ? xPun : RGAP - 64;
                if (!me && InPit(d.mPitModes[i])) { Ui.Box(g, nameEnd, y); nameEnd -= 42; }
                Theme.Txt(g, d.Name(i), me ? Theme.SB(16) : Theme.S(16), tx, XNAME, y, nameEnd - XNAME, Ui.RH, -1);

                string gap = "";
                Color gc = tx;
                if (race)
                {
                    if (i == leader) { gap = "líder"; gc = dim; }
                    else
                    {
                        int refCar = interval ? all[all.IndexOf(i) - 1] : leader;
                        int laps;
                        double gs = c.T.RaceGap(d, i, refCar, out laps);
                        if (laps > 0) { gap = "+" + laps + "V"; gc = me ? Theme.Ink : Theme.Behind; }
                        else if (gs >= 0) gap = "+" + gs.ToString(gs < 100 ? "0.0" : "0", CultureInfo.InvariantCulture);
                    }
                }
                else
                {
                    float b = d.mFastestLapTimes[i], lb = leader >= 0 ? d.mFastestLapTimes[leader] : -1;
                    if (i != leader && b > 0 && lb > 0) gap = "+" + (b - lb).ToString("0.000", CultureInfo.InvariantCulture);
                }
                Theme.Txt(g, gap, Theme.M(15.5f), gc, RGAP - 62, y, 62, Ui.RH, 1);

                // última: roxo = melhor da sessão, verde = melhor do piloto. melhor: roxo só na mais rápida de todos.
                float last = d.mLastLapTimes[i], best = d.mFastestLapTimes[i];
                bool lastIsBest = last > 0 && bestOverall > 0 && Math.Abs(last - bestOverall) < 0.0005f;
                bool lastPb = last > 0 && best > 0 && Math.Abs(last - best) < 0.0005f;
                Theme.Txt(g, last > 0 ? Theme.LapTime(last) : "-", Theme.M(15.5f), me ? Theme.Ink : (lastIsBest ? Theme.Purple : (lastPb ? Theme.Green : Theme.Dim)), RLAST - 76, y, 76, Ui.RH, 1);
                bool bestIsOverall = best > 0 && Math.Abs(best - bestOverall) < 0.0005f;
                Theme.Txt(g, best > 0 ? Theme.LapTime(best) : "-", Theme.M(15.5f), me ? Theme.Ink : (bestIsOverall ? Theme.Purple : Theme.Text), RBEST - 76, y, 76, Ui.RH, 1);
                y += Ui.RH;
            }
        }
    }
}
