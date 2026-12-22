using System;
using System.Drawing;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ VOLTA MELHOR (v5.5)
    /// <summary>
    /// Alerta de volta melhor (treino e classificação), no molde da Batalha: aparece quando um piloto entra no setor 3 com o
    /// S1 + S2 mais rápido que o da melhor volta dele; mostra o parcial, a diferença para o P1, quanto ganha sobre o melhor
    /// dele e para que posição pode subir. Verde: melhora a própria volta; roxo: pode fazer a pole. Some na linha.
    /// </summary>
    public sealed class TvImprovePainter : TvPainter
    {
        const float W = 400, HEAD = 30, BODY = 64, GW = 112;
        public TvImprovePainter() : base("tv_volta_melhor", "TV: Volta melhor", 0.79f, 0.91f) { Hz = 6; }
        public override SizeF Measure(Ctx c) { return new SizeF(W, HEAD + BODY); }
        public override bool HasContent(Ctx c) { return Live(c) && c.B.VoltaMelhor != null && c.B.Car(c.B.VoltaMelhor.I) != null; }

        static readonly Color Slower = Color.FromArgb(255, 107, 107);

        public override void Paint(Graphics g, Ctx c)
        {
            float h = HEAD + BODY;
            if (!HasContent(c)) { Placeholder(g, c, W, h, "VOLTA MELHOR (aparece no setor 3)"); return; }
            BImprove v = c.B.VoltaMelhor;
            BCar car = c.B.Car(v.I);
            Color k = v.Pole ? Theme.Purple : Theme.Green;
            Theme.Fill(g, Theme.Solid, 0, 0, W, h);
            Theme.Fill(g, Over, 0, 0, W, HEAD);
            Theme.Fill(g, k, 0, 0, 5, HEAD);
            Theme.Txt(g, "VOLTA MELHOR · SETOR 3", Theme.SB(13.5f), Theme.Text, 15, 0, 220, HEAD, -1);
            Theme.Txt(g, v.Alvo, Theme.SB(12), k, W - 190, 0, 180, HEAD, 1);
            // piloto
            Theme.Txt(g, "P" + car.Pos, Theme.MB(15.5f), Theme.Dim, 14, HEAD + 3, 40, 30, -1);
            Theme.Fill(g, car.Cor, 52, HEAD + 10, 4, 17);
            Theme.Txt(g, Upper(car.Nome), Theme.SB(16), Theme.Text, 64, HEAD + 3, W - GW - 72, 30, -1);
            // parcial e diferença para o P1
            Font lf = Theme.S(13), vf = Theme.MB(13.5f);
            float x = 14;
            Theme.Txt(g, "S1 + S2", lf, Theme.Dim, x, HEAD + 34, 60, 24, -1); x += Theme.Measure("S1 + S2", lf) + 6;
            Theme.Txt(g, v.Parcial, vf, Theme.Text, x, HEAD + 34, 90, 24, -1); x += Theme.Measure(v.Parcial, vf) + 16;
            if (v.VsP1.Length > 0)
            {
                Theme.Txt(g, "vs P1", lf, Theme.Dim, x, HEAD + 34, 50, 24, -1); x += Theme.Measure("vs P1", lf) + 6;
                Theme.Txt(g, v.VsP1, vf, v.VsP1Tipo == "menos" ? Theme.Purple : (v.VsP1Tipo == "mais" ? Slower : Theme.Text), x, HEAD + 34, 80, 24, -1);
            }
            // quanto ganha sobre a melhor volta dele
            Theme.Fill(g, Over, W - GW, HEAD, GW, BODY);
            Theme.Txt(g, v.Ganho, Theme.MB(26), k, W - GW, HEAD + 4, GW, 38, 0);
            Theme.Txt(g, "VS MELHOR DELE", Theme.SB(10.5f), Theme.Faint, W - GW, HEAD + 41, GW, 18, 0);
        }
    }
}
