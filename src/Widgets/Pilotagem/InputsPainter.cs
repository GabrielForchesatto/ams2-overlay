using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ PEDAIS
    public sealed class InputsPainter : Painter
    {
        // Medidas no tamanho padrão. Mais largura = histórico mais longo (mais curvas na tela); mais altura = gráfico mais alto.
        const float W0 = 272, TW0 = 194, TH0 = 83;
        const int HIST0 = 160, HIST = HIST0 * MaxStretch / 100;
        readonly float[] thr = new float[HIST], brk = new float[HIST], clu = new float[HIST];
        float W = W0, TH = TH0;
        int hist = HIST0;
        public override bool CanWiden { get { return true; } }
        public override bool CanHeighten { get { return true; } }

        void Dims(Ctx c)
        {
            float tw = TW0 * Wm(c);
            W = W0 - TW0 + tw; TH = TH0 * Hm(c);
            hist = Math.Max(20, Math.Min(HIST, (int)Math.Round(HIST0 * tw / TW0)));
        }
        int head;
        public InputsPainter() : base("pedais", "Pedais", 0.62f, 0.86f) { }
        bool Steer(Ctx c) { return c.Cfg.GetB(Key, "volante", false); }
        public override SizeF Measure(Ctx c) { Dims(c); return new SizeF(W, 10 + TH + 10 + (Steer(c) ? 14 : 0)); }

        void Values(Ctx c, out float t, out float b, out float cl, out float st)
        {
            SharedMemory d = c.D;
            if (c.Cfg.GetB(Key, "entrada_bruta", false)) { t = d.mUnfilteredThrottle; b = d.mUnfilteredBrake; cl = d.mUnfilteredClutch; st = d.mUnfilteredSteering; }
            else { t = d.mThrottle; b = d.mBrake; cl = d.mClutch; st = d.mSteering; }
        }

        public override void Tick(Ctx c)
        {
            float t, b, cl, st;
            Values(c, out t, out b, out cl, out st);
            head = (head + 1) % HIST;
            thr[head] = t; brk[head] = b; clu[head] = cl;
        }

        public override void Paint(Graphics g, Ctx c)
        {
            float t, b, cl, st;
            Values(c, out t, out b, out cl, out st);
            SizeF sz = Measure(c);
            Theme.Panel(g, W, sz.Height);
            float tx = 10, ty = 10, tw = W - (W0 - TW0);
            Theme.Round(g, Color.FromArgb(72, 0, 0, 0), tx, ty, tw, TH, 6);
            // freio amarelo enquanto o ABS atua
            bool abs = c.D.mAntiLockActive;
            Color bc = abs ? Theme.Yellow : Theme.Red;
            DrawTrace(g, clu, Theme.Blue, tx, ty, tw, TH, 1.2f);
            DrawTrace(g, thr, Theme.Green, tx, ty, tw, TH, 2.2f);
            DrawTrace(g, brk, bc, tx, ty, tw, TH, 2.2f);

            float bx = tx + tw + 10;
            VBar(g, bx, ty, cl, Theme.Blue);
            VBar(g, bx + 18, ty, b, bc);
            VBar(g, bx + 36, ty, t, Theme.Green);

            if (!Steer(c)) return;
            float sy = ty + TH + 8, sh = 6, sx0 = 10, sw = W - 20, cx = sx0 + sw / 2f;
            Theme.Round(g, Ui.TrackBg, sx0, sy, sw, sh, sh / 2);
            float s = Math.Max(-1, Math.Min(1, st));
            if (Math.Abs(s) > 0.005f)
            {
                float len = Math.Max(3, sw / 2f * Math.Abs(s));
                Theme.Round(g, Theme.Accent, s >= 0 ? cx : cx - len, sy, len, sh, sh / 2);
            }
            Theme.Fill(g, Theme.Text, cx - 1, sy - 2, 2, sh + 4);
        }

        void DrawTrace(Graphics g, float[] buf, Color col, float x, float y, float w, float h, float width)
        {
            int n = hist;
            PointF[] pts = new PointF[n];
            for (int k = 0; k < n; k++)
            {
                int idx = (head - (n - 1) + k + HIST) % HIST; // as últimas n amostras, da mais antiga à mais nova
                float v = Math.Max(0, Math.Min(1, buf[idx]));
                pts[k] = new PointF(x + 4 + (w - 8) * k / (n - 1), y + h - 5 - v * (h - 10));
            }
            using (Pen p = new Pen(col, width)) { p.LineJoin = LineJoin.Round; g.DrawLines(p, pts); }
        }

        void VBar(Graphics g, float x, float y, float v, Color col)
        {
            v = Math.Max(0, Math.Min(1, v));
            Theme.Round(g, Ui.TrackBg, x, y, 12, TH, 6);
            float fh = TH * v;
            if (fh > 1) Theme.Round(g, col, x, y + TH - fh, 12, fh, Math.Min(6, fh / 2));
        }
    }
}
