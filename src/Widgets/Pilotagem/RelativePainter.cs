using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ RELATIVO
    public sealed class RelativePainter : Painter
    {
        const float W0 = 320, PAD = 5;
        float W = W0; // mais largura = nomes inteiros
        public override bool CanWiden { get { return true; } }
        public override bool CanHeighten { get { return true; } }
        public override string RowsKey { get { return "carros_cada_lado"; } }
        public override int RowsDefault { get { return 3; } }
        public override int RowsMax { get { return 8; } }
        public RelativePainter() : base("relativo", "Relativo", 0.62f, 0.62f) { Hz = 10; }
        int Side(Ctx c) { return Math.Max(1, Math.Min(8, c.Cfg.GetI(Key, "carros_cada_lado", 3))); }
        public override SizeF Measure(Ctx c) { W = W0 * Wm(c); return new SizeF(W, PAD * 2 + Ui.RH * (Side(c) * 2 + 1)); }

        struct Item { public int I; public double Gap; public bool Est; }

        public override void Paint(Graphics g, Ctx c)
        {
            SharedMemory d = c.D;
            SizeF sz = Measure(c);
            Theme.Panel(g, W, sz.Height);
            int n = Side(c);
            int p = d.Player;
            if (p < 0 || !d.mParticipantInfo[p].mIsActive) { Theme.Txt(g, "aguardando dados", Theme.S(13), Theme.Dim, 0, 0, W, sz.Height, 0); return; }

            List<Item> ahead = new List<Item>(), behind = new List<Item>();
            int cnt = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < cnt; i++)
            {
                if (i == p || !d.mParticipantInfo[i].mIsActive) continue;
                if (d.mPitModes[i] == SM.PIT_IN_GARAGE) continue;
                uint rs = d.mRaceStates[i];
                if (rs == SM.RACESTATE_DNF || rs == SM.RACESTATE_RETIRED || rs == SM.RACESTATE_DISQUALIFIED) continue;
                Item it; it.I = i; it.Gap = c.T.RelGap(d, p, i, out it.Est);
                if (it.Gap > 0) ahead.Add(it); else behind.Add(it);
            }
            ahead.Sort((a, b) => a.Gap.CompareTo(b.Gap));
            behind.Sort((a, b) => b.Gap.CompareTo(a.Gap));

            bool race = IsRace(d);
            DrawRow(g, c, PAD + n * Ui.RH, p, 0, false, true, race);
            for (int k = 0; k < n && k < ahead.Count; k++) DrawRow(g, c, PAD + (n - 1 - k) * Ui.RH, ahead[k].I, ahead[k].Gap, ahead[k].Est, false, race);
            for (int k = 0; k < n && k < behind.Count; k++) DrawRow(g, c, PAD + (n + 1 + k) * Ui.RH, behind[k].I, behind[k].Gap, behind[k].Est, false, race);
        }

        void DrawRow(Graphics g, Ctx c, float y, int i, double gap, bool est, bool me, bool race)
        {
            SharedMemory d = c.D;
            ParticipantInfo pi = d.mParticipantInfo[i];
            if (me) Ui.MeRow(g, W, y);
            // vermelho: está uma volta à frente; azul: retardatário
            int lapRel = race && !me ? LapDiff(d, i) : 0;
            Color tx = me ? Theme.Ink : (lapRel > 0 ? Theme.Ahead : (lapRel < 0 ? Theme.Behind : Theme.Text));

            Ui.Pos(g, pi.mRacePosition, me, false, 13, y);
            Ui.ClassBar(g, me ? Theme.Ink : Theme.ClassColor(d.CarClass(i)), 49, y);
            float right = W - 13 - 56;
            if (!me && InPit(d.mPitModes[i])) { Ui.Box(g, right, y); right -= 42; }
            Theme.Txt(g, d.Name(i), me ? Theme.SB(16) : Theme.S(16), tx, 60, y, right - 62, Ui.RH, -1);
            if (me) return;
            string gs = Math.Abs(gap).ToString(Math.Abs(gap) < 100 ? "0.0" : "0", CultureInfo.InvariantCulture);
            Theme.Txt(g, (gap > 0 ? "-" : "+") + gs, Theme.M(16), est ? Theme.Dim : tx, W - 13 - 60, y, 60, Ui.RH, 1);
        }
    }
}
