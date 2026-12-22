using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ PILOTO EM FOCO
    public sealed class TvFocusPainter : TvPainter
    {
        const float W = 880, H = 74, SX = 400, PW = 82;
        int lastFocus = -1;
        double focusSince = -100;
        public TvFocusPainter() : base("tv_piloto", "TV: Piloto em foco", 0.32f, 0.86f) { Hz = 10; }
        /// <summary>v5.2: aba com S1, S2, S3 e VOLTA em cima do nome (opção "setores", ligada por padrão). v5.5: 58 px, com a
        /// diferença para o líder embaixo de cada tempo (era 36: TAB_52 é a altura da 5.2, para a migração de quem já tinha a aba).</summary>
        public const float TAB = 58, TAB_52 = 36;
        const float ROW1 = 31; // linha do rótulo e do tempo; a da diferença vem embaixo
        const float SW = 118, LW = 150;
        static bool Tab(Ctx c) { return c.Cfg.GetB("tv_piloto", "setores", true); }
        public override SizeF Measure(Ctx c) { return new SizeF(W, H + (Tab(c) ? TAB : 0)); }

        static Color SecColor(string k) { return k == "roxo" ? Theme.Purple : (k == "verde" ? Theme.Green : (k == "amarelo" ? Theme.Yellow : Color.Empty)); }

        /// <summary>Os 4 quadros: setor fechado com a cor e o traço em cima; o que está correndo com fundo mais claro e o traço na cor de destaque.</summary>
        static void PaintSectors(Graphics g, Ctx c, BSectors s)
        {
            float x = PW + 6;
            string[] lbl = { "S1", "S2", "S3", "VOLTA" };
            for (int k = 0; k < 4; k++)
            {
                float w = k < 3 ? SW : LW;
                string t = s != null ? s.T[k] : "–";
                Color col = s != null ? SecColor(s.Cor[k]) : Color.Empty;
                bool now = s != null && (s.Atual == k || (k == 3 && s.Atual >= 0));
                Theme.Fill(g, Color.FromArgb(245, 32, 36, 46), x, 0, w, TAB);
                if (now) Theme.Fill(g, Color.FromArgb(14, 255, 255, 255), x, 0, w, TAB);
                Color line = col != Color.Empty ? col : (now ? Acc(c) : Color.Empty);
                if (line != Color.Empty) Theme.Fill(g, line, x, 0, w, 3);
                if (k > 0) Theme.Fill(g, k == 3 ? Color.FromArgb(40, 255, 255, 255) : Color.FromArgb(20, 255, 255, 255), x, 3, 1, TAB - 3);
                Theme.Txt(g, lbl[k], Theme.SB(12), Theme.Dim, x + 12, 4, 60, ROW1, -1);
                Color tc = col != Color.Empty ? col : (t == "–" ? Theme.Faint : Theme.Text);
                Theme.Txt(g, t, Theme.MB(18), tc, x, 4, w - 12, ROW1, 1);
                // diferença para o líder: vermelho mais lento, verde mais rápido
                string dt = s != null ? s.Dif[k] : "–";
                string dk = s != null ? s.DifTipo[k] : "";
                Color dc = dk == "mais" ? Color.FromArgb(255, 107, 107) : (dk == "menos" ? Theme.Green : Theme.Faint);
                Theme.Txt(g, dt, Theme.SB(13.5f), dc, x, ROW1 + 1, w - 12, TAB - ROW1 - 4, 1);
                x += w;
            }
        }

        public override void Tick(Ctx c)
        {
            if (c.B != null && c.B.Foco != lastFocus) { lastFocus = c.B.Foco; focusSince = c.Time; }
        }

        public override bool HasContent(Ctx c)
        {
            if (!Live(c) || c.B.Car(c.B.Foco) == null) return false;
            return !c.Cfg.GetB(Key, "auto", false) || c.Time - focusSince < 10;
        }

        public override void Paint(Graphics g, Ctx c)
        {
            BModel m = c.B;
            BCar car = Live(c) ? m.Car(m.Foco) : null;
            if (car == null) { Placeholder(g, c, W, H + (Tab(c) ? TAB : 0), "PILOTO EM FOCO (aguardando dados)"); return; }
            Color acc = Acc(c);
            if (Tab(c)) { PaintSectors(g, c, m.Setores); g.TranslateTransform(0, TAB); }
            // rodapé de TV: posição num bloco inclinado, nome grande e os tempos à direita
            Theme.Fill(g, Theme.Solid, PW - 14, 0, SX - PW + 14, H);
            Theme.Fill(g, Color.FromArgb(242, 18, 21, 27), SX, 0, W - SX, H);
            Slant(g, acc, 0, 0, PW, H, 13);
            Theme.Txt(g, car.Pos.ToString(CI), Theme.MB(42), Theme.Ink, 0, 0, PW - 10, H + 2, 0);
            Theme.Fill(g, car.Cor, PW + 6, 14, 4, H - 28);
            Font nf = Theme.SB(25);
            string nm = Upper(car.Nome);
            Theme.Txt(g, nm, nf, Theme.Text, PW + 22, 10, SX - PW - 30, 34, -1);
            if (!string.IsNullOrEmpty(car.Numero))
                Theme.Txt(g, "#" + car.Numero, Theme.S(17), Theme.Dim, PW + 30 + Math.Min(SX - PW - 90, Theme.Measure(nm, nf)), 12, 60, 34, -1);
            // classe só quando a sessão tem mais de uma (o nome interno do jogo só repetia o carro)
            bool multi = false;
            foreach (BCar o in m.Lista) if (o.Classe != car.Classe) { multi = true; break; }
            string carLine = car.Carro + (multi && !string.IsNullOrEmpty(car.Classe) && car.Classe != car.Carro ? "  ·  " + car.Classe : "");
            Theme.Txt(g, carLine, Theme.S(14), Theme.Dim, PW + 22, 43, SX - PW - 30, 22, -1);

            int k = m.IndexOf(car.I);
            BCar ahead = k > 0 ? m.Lista[k - 1] : null, behind = k >= 0 && k + 1 < m.Lista.Count ? m.Lista[k + 1] : null;
            string[] lbl = { "ÚLTIMA", "MELHOR", "À FRENTE", "ATRÁS" };
            string[] val = { car.Ultima == "" ? "-" : car.Ultima, car.Melhor == "" ? "-" : car.Melhor,
                             ahead != null ? (ahead.Sigla + " " + car.Int).Trim() : "-", behind != null ? (behind.Sigla + " " + behind.Int).Trim() : "-" };
            Color[] col = { car.UltimaTipo == "roxo" ? Theme.Purple : (car.UltimaTipo == "verde" ? Theme.Green : Theme.Text),
                            car.MelhorSessao ? Theme.Purple : Theme.Text, Theme.Text, Theme.Text };
            float cw = (W - SX - 28) / 4f;
            for (int i = 0; i < 4; i++)
            {
                float x = SX + 22 + i * cw;
                Theme.Txt(g, lbl[i], Theme.SB(12.5f), Theme.Faint, x, 13, cw, 18, -1);
                Theme.Txt(g, val[i], Theme.MB(20), col[i], x, 32, cw - 8, 30, -1);
            }
            if (Tab(c)) g.TranslateTransform(0, -TAB);
        }
    }
}
