using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ TEMPOS AO LADO DA LISTA DO JOGO (v2.8)
    /// <summary>
    /// Só as colunas Melhor volta e Última volta, uma linha por posição (P1 em cima), sem nomes: o autor põe ao lado
    /// da lista de posições do jogo, que continua sendo a que troca a câmera. Desenhado pela Classificação da TV
    /// (tv_torre) quando o quadro completo está desligado.
    /// Estilo "jogo" (v2.13, medido num print da corrida em 15/11): extensão da lista do AMS2, para parecer nativa:
    /// fundo preto com 32% de opacidade (calculado comparando pixels fora e dentro do painel do jogo), margem de 7,4 em
    /// cima e embaixo, linhas de 25 (33,3 px no QHD), Segoe UI Bold com dígitos de 16 px (a fonte do jogo, parecida com
    /// Roboto, não está no PC), texto branco sem sombra, sem destaque de linha e uma linha por carro, como o jogo.
    /// (v2.10: primeira versão do estilo jogo, medida numa foto:
    /// 26 px (medido no print do autor: 15 linhas do jogo = 9,5 das nossas de 32), fundo cinza translúcido, texto
    /// branco em negrito com sombra, carro da câmera em branco com texto escuro, sem cabeçalho.)
    /// Estilo "tv": o de antes (blocos escuros com fio entre as linhas e cabeçalho).
    /// </summary>
    public sealed class TvTimesPainter
    {
        const float COLW = 96, PADX = 10, CAPH = 24;
        const float GCOLW = 74, GPADX = 9, GPADV = 7.4f; // estilo jogo: coluna do tamanho do tempo, margens do painel do jogo
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static readonly Color GameBg = Color.FromArgb(82, 0, 0, 0);   // preto a 32%, como o painel do jogo
        static readonly Color GameSel = Color.FromArgb(238, 246, 246, 246);  // linha selecionada: branca
        static readonly Color GameInk = Color.FromArgb(30, 30, 32);

        static bool GameStyle(Ctx c) { return c.Cfg.Get("tv_torre", "estilo", "jogo") != "tv"; }
        static float Gap(Ctx c) { return GameStyle(c) ? 0 : 2; }
        static float PadV(Ctx c) { return GameStyle(c) ? GPADV : 0; }
        /// <summary>Estilo jogo: roxo/verde só com a opção "cores" (o jogo usa só branco) e linha da câmera só com "destacar_camera".</summary>
        static bool Colors(Ctx c) { return c.Cfg.GetB("tv_torre", "cores", !GameStyle(c)); }
        static bool Highlight(Ctx c) { return c.Cfg.GetB("tv_torre", "destacar_camera", !GameStyle(c)); }
        // com uma casa decimal (v2.11): a lista do jogo no QHD tem 32,8 px por linha = 24,6 na escala 1,333; inteiro não casava
        static float Pitch(Ctx c) { return Math.Max(18, Math.Min(64, c.Cfg.GetF("tv_torre", "altura_linha", GameStyle(c) ? 24.6f : 32))); }
        static bool Head(Ctx c) { return c.Cfg.GetB("tv_torre", "cabecalho_tempos", !GameStyle(c)); }
        /// <summary>Colunas (v2.12): "ambas" (padrão), "ultima" (só a última volta) ou "melhor" (só a melhor).</summary>
        static bool ShowBest(Ctx c) { return c.Cfg.Get("tv_torre", "colunas", "ultima") != "ultima"; }
        static bool ShowLast(Ctx c) { return c.Cfg.Get("tv_torre", "colunas", "ultima") != "melhor"; }
        static int NCols(Ctx c) { return (ShowBest(c) ? 1 : 0) + (ShowLast(c) ? 1 : 0); }
        static float Width(Ctx c) { return GameStyle(c) ? GPADX * 2 + GCOLW * NCols(c) : PADX * 2 + COLW * NCols(c); }
        static int Rows(Ctx c, int count)
        {
            // estilo jogo: uma linha por carro, como a lista do jogo (opção acompanhar_jogo); senão, as linhas escolhidas
            if (GameStyle(c) && c.Cfg.GetB("tv_torre", "acompanhar_jogo", true)) return Math.Min(30, count);
            int max = Math.Max(5, Math.Min(24, c.Cfg.GetI("tv_torre", TvResultPainter.RowsKeyName, TvResultPainter.RowsDefault12)));
            return Math.Min(max, count);
        }

        public SizeF Measure(Ctx c, int count)
        {
            float gap = Gap(c);
            return new SizeF(Width(c), (Head(c) ? CAPH + gap : 0) + Math.Max(1, Rows(c, count)) * Pitch(c) - gap + PadV(c) * 2);
        }

        public void Paint(Graphics g, Ctx c, BModel m)
        {
            bool game = GameStyle(c);
            float gap = Gap(c), pitch = Pitch(c), rh = pitch - gap, w = Width(c);
            float padx = game ? GPADX : PADX, colw = game ? GCOLW : COLW;
            bool sb = ShowBest(c), sl = ShowLast(c);
            float xBest = padx, xLast = padx + (sb ? colw : 0);
            int rows = Rows(c, m.Lista.Count);
            float y = 0;
            if (Head(c))
            {
                Theme.Fill(g, game ? GameBg : Theme.Solid, 0, 0, w, CAPH);
                if (sb) Theme.Txt(g, "MELHOR", Theme.SB(12), game ? Color.FromArgb(225, 228, 232) : Theme.Faint, xBest, 0, colw, CAPH, 1);
                if (sl) Theme.Txt(g, "ÚLTIMA", Theme.SB(12), game ? Color.FromArgb(225, 228, 232) : Theme.Faint, xLast, 0, colw, CAPH, 1);
                y = CAPH + gap;
            }
            if (game) { Theme.Fill(g, GameBg, 0, y, w, rows * pitch + PadV(c) * 2); y += PadV(c); } // um fundo só, como a lista do jogo
            // estilo jogo: dígitos de 16 px numa linha de 33,3 px = fonte de 0,705 da linha (Segoe UI Bold 23,5 px no QHD)
            Font f = game ? Theme.F("Segoe UI", Math.Max(12, pitch * 0.68f), FontStyle.Bold) : Theme.M(Math.Min(17, Math.Max(12, rh * 0.52f)));
            bool colors = Colors(c), hl = Highlight(c);
            Color acc = m.Cor;
            for (int k = 0; k < rows; k++)
            {
                BCar car = m.Lista[k];
                bool sel = hl && car.I == m.Foco; // carro da câmera
                if (game) { if (sel) Theme.Fill(g, GameSel, 0, y, w, rh); }
                else
                {
                    Theme.Fill(g, Theme.Solid, 0, y, w, rh);
                    if (sel) Theme.Fill(g, Theme.WithAlpha(acc, 70), 0, y, w, rh);
                }
                Color txt = game ? (sel ? GameInk : Color.White) : Theme.Text;
                Color purple = game && sel ? Color.FromArgb(118, 52, 196) : Theme.Purple;
                Color green = game && sel ? Color.FromArgb(18, 128, 62) : Theme.Green;
                Color bc = colors && car.MelhorSessao ? purple : (car.Fora ? Theme.Dim : txt);
                Color lc = colors && car.UltimaTipo == "roxo" ? purple : (colors && car.UltimaTipo == "verde" ? green : (car.Fora ? Theme.Dim : txt));
                // v3.5: só quem está correndo mostra tempo; garagem, abandono e desclassificado ficam com a linha vazia
                // (a linha continua, para os tempos seguirem alinhados com os nomes da lista do jogo)
                if (!car.Correndo) { y += pitch; continue; }
                string best = string.IsNullOrEmpty(car.Melhor) ? "-" : car.Melhor, last = string.IsNullOrEmpty(car.Ultima) ? "-" : car.Ultima;
                // estilo jogo sem sombra desde a 2.13: o texto do jogo não tem
                if (sb) Theme.Txt(g, best, f, bc, xBest, y, colw, rh + 1, 1);
                if (sl) Theme.Txt(g, last, f, lc, xLast, y, colw, rh + 1, 1);
                y += pitch;
            }
        }
    }
}
