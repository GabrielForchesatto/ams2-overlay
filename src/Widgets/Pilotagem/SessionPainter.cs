using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ SESSÃO
    public sealed class SessionPainter : Painter
    {
        const float H = 37, PAD = 15, GAP = 16;
        public SessionPainter() : base("sessao", "Sessão", 0.012f, 0.06f) { Hz = 2; }

        /// <summary>Partes da faixa: sessão, posição/total, volta ou tempo, relógio.</summary>
        static void Parts(Ctx c, out string sess, out string pos, out string tot, out string prog, out string clock)
        {
            SharedMemory d = c.D;
            sess = SessionName(d.mSessionState);
            if (sess == "CLASSIFICACAO") sess = "CLASSIFICAÇÃO"; else if (sess == "SESSAO") sess = "SESSÃO"; else if (sess == "VOLTA DE APRESENTACAO") sess = "APRESENTAÇÃO";
            pos = ""; tot = "";
            int p = d.Player;
            if (p >= 0)
            {
                int active = 0;
                for (int i = 0; i < Math.Min(d.mNumParticipants, SM.MAX); i++) if (d.mParticipantInfo[i].mIsActive) active++;
                pos = "P" + d.mParticipantInfo[p].mRacePosition; tot = "/" + active;
            }
            prog = Progress(d);
            clock = DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        public override SizeF Measure(Ctx c)
        {
            string s, p, t, pr, cl;
            Parts(c, out s, out p, out t, out pr, out cl);
            float w = PAD * 2 + Theme.Measure(s, Theme.SB(15)) + GAP + Theme.Measure(cl, Theme.M(15));
            if (p.Length > 0) w += Theme.Measure(p, Theme.MB(15.5f)) + Theme.Measure(t, Theme.M(12.5f)) + GAP;
            if (pr.Length > 0) w += Theme.Measure(pr, Theme.MB(15.5f)) + GAP;
            return new SizeF((float)Math.Ceiling(w) + 2, H);
        }

        public override void Paint(Graphics g, Ctx c)
        {
            string s, p, t, pr, cl;
            Parts(c, out s, out p, out t, out pr, out cl);
            SizeF sz = Measure(c);
            Theme.Panel(g, sz.Width, H);
            float x = PAD, w;
            w = Theme.Measure(s, Theme.SB(15)); Theme.Txt(g, s, Theme.SB(15), Theme.Accent, x, 0, w + 2, H, -1); x += w + GAP;
            if (p.Length > 0)
            {
                w = Theme.Measure(p, Theme.MB(15.5f)); Theme.Txt(g, p, Theme.MB(15.5f), Theme.Text, x, 0, w + 2, H, -1); x += w;
                w = Theme.Measure(t, Theme.M(12.5f)); Theme.Txt(g, t, Theme.M(12.5f), Theme.Dim, x, 1, w + 2, H, -1); x += w + GAP;
            }
            if (pr.Length > 0) { w = Theme.Measure(pr, Theme.MB(15.5f)); Theme.Txt(g, pr, Theme.MB(15.5f), Theme.Text, x, 0, w + 2, H, -1); x += w + GAP; }
            Theme.Txt(g, cl, Theme.M(15), Theme.Dim, x, 0, Theme.Measure(cl, Theme.M(15)) + 2, H, -1);
        }
    }
}
