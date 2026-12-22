using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ MAPA DA PISTA
    public sealed class TvMapPainter : TvPainter
    {
        const float W = 300, PAD = 0.07f;
        public TvMapPainter() : base("tv_mapa", "TV: Mapa da pista", 0.855f, 0.70f) { Hz = 10; }

        static bool Ready(Ctx c) { return c.B != null && c.B.Map != null && c.B.Map.Points.Length > 20; }
        /// <summary>Faixa embaixo para o "aprendendo a pista" (só enquanto o traçado não está completo).</summary>
        static float Strip(Ctx c) { return Ready(c) && c.B.Map.Complete < 0.95f ? 22 : 0; }

        void Bounds(Ctx c, out float x0, out float y0, out float x1, out float y1)
        {
            // o retângulo do mapa inclui as posições dos carros enquanto o traçado não está completo (nada sai do quadro)
            TrackMap tm = c.B.Map;
            x0 = tm.OffX; y0 = tm.OffY; x1 = tm.OffX + tm.Largura; y1 = tm.OffY + tm.Altura;
            x0 -= PAD; y0 -= PAD; x1 += PAD; y1 += PAD;
        }

        public override SizeF Measure(Ctx c)
        {
            if (!Ready(c)) return new SizeF(W, W * 0.6f);
            float x0, y0, x1, y1; Bounds(c, out x0, out y0, out x1, out y1);
            return new SizeF(W, (float)Math.Round(W * Math.Max(0.45f, Math.Min(1.25f, (y1 - y0) / (x1 - x0)))) + Strip(c));
        }

        public override void Paint(Graphics g, Ctx c)
        {
            SizeF sz = Measure(c);
            if (!Live(c)) { Placeholder(g, c, W, sz.Height, "MAPA (aguardando dados)"); return; }
            Theme.Panel(g, W, sz.Height);
            if (!Ready(c)) { Theme.Caption(g, "Aprendendo o traçado...", Theme.Dim, 0, 0, W, sz.Height, 0); return; }
            BModel m = c.B;
            bool mirror = c.Cfg.GetB(Key, "espelhar", false);
            float x0, y0, x1, y1; Bounds(c, out x0, out y0, out x1, out y1);
            float mh = sz.Height - Strip(c);
            float sc = Math.Min(W / (x1 - x0), mh / (y1 - y0));
            float ox = (W - (x1 - x0) * sc) / 2, oy = (mh - (y1 - y0) * sc) / 2;
            Func<float, float, PointF> P = (px, py) => new PointF(ox + ((mirror ? (x0 + x1 - px) : px) - x0) * sc, oy + (py - y0) * sc);

            PointF[][] segs = m.Map.Segments;
            Theme.Cached(g, "mapa3|" + m.MapaVersao + "|" + W + "x" + sz.Height + "|" + mirror, W, sz.Height, g2 =>
            {
                // traçado branco limpo sobre o vidro; trechos ainda não aprendidos ficam abertos (sem linha reta por cima)
                using (Pen light = new Pen(Color.FromArgb(235, 255, 255, 255), W * 0.014f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    foreach (PointF[] s in segs)
                        if (s.Length > 1) g2.DrawLines(light, Array.ConvertAll(s, q => P(q.X, q.Y)));
            });
            if (m.Map.Complete < 0.95f)
                Theme.Caption(g, "Aprendendo a pista " + (int)Math.Round(m.Map.Complete * 100) + "%", Theme.Dim, 10, sz.Height - 20, W - 20, 16, -1);

            BCar focus = null;
            for (int k = m.Lista.Count - 1; k >= 0; k--)
            {
                BCar car = m.Lista[k];
                if (!car.NoMapa || car.Fora) continue;
                if (car.I == m.Foco) { focus = car; continue; }
                // v5.2: círculo com o número da posição, como no OBS
                PointF p = P(car.X, car.Y);
                Color col = car.Pos == 1 ? Gold : car.Cor;
                int a = car.Estado == "box" ? 90 : 255;
                Theme.Ellipse(g, Color.FromArgb(a * 190 / 255, 0, 0, 0), p.X - 10, p.Y - 10, 20, 20);
                Theme.Ellipse(g, Theme.WithAlpha(col, a), p.X - 8.5f, p.Y - 8.5f, 17, 17);
                Theme.Txt(g, car.Pos.ToString(CI), Theme.SB(11), Color.FromArgb(a, 11, 13, 18), p.X - 12, p.Y - 9, 24, 19, 0);
            }
            if (focus != null)
            {
                // carro da câmera: maior, com contorno branco, o número e a sigla ao lado
                PointF p = P(focus.X, focus.Y);
                Theme.Ellipse(g, Color.White, p.X - 13, p.Y - 13, 26, 26);
                Theme.Ellipse(g, Acc(c), p.X - 10.5f, p.Y - 10.5f, 21, 21);
                Theme.Txt(g, focus.Pos.ToString(CI), Theme.SB(12.5f), Theme.On(Acc(c)), p.X - 14, p.Y - 10, 28, 21, 0);
                Theme.Txt(g, focus.Sigla, Theme.SB(13), Color.White, p.X + 15, p.Y - 26, 50, 18, -1);
            }
        }
    }
}
