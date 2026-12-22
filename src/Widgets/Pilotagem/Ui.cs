using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    /// <summary>
    /// Peças do visual 2.0 dos widgets de pilotagem: vidro escuro arredondado, sem faixa de título, um número principal
    /// por widget e cor só com significado. A linha do jogador é a única com cor cheia.
    /// </summary>
    static class Ui
    {
        public const float RH = 30;
        public static readonly Color PillBg = Color.FromArgb(23, 255, 255, 255);
        public static readonly Color Gold = Color.FromArgb(226, 185, 59), GoldInk = Color.FromArgb(32, 23, 0);
        public static readonly Color MePill = Color.FromArgb(46, 4, 18, 29);
        public static readonly Color TrackBg = Color.FromArgb(26, 255, 255, 255);
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;

        /// <summary>Fundo da linha do jogador (azul cheio, cantos arredondados).</summary>
        public static void MeRow(Graphics g, float w, float y) { Theme.Round(g, Theme.Accent, 4, y + 1, w - 8, RH - 2, 6); }

        /// <summary>Posição numa "pílula".</summary>
        public static void Pos(Graphics g, uint pos, bool me, bool gold, float x, float y)
        {
            bool gd = gold && !me;
            Theme.Round(g, gd ? Gold : (me ? MePill : PillBg), x, y + 5.5f, 28, 19, 5);
            Theme.Txt(g, pos > 0 ? pos.ToString(CI) : "-", Theme.MB(13.5f), gd ? GoldInk : (me ? Theme.Ink : Theme.Text), x, y + 5.5f, 28, 20, 0);
        }

        public static void ClassBar(Graphics g, Color c, float x, float y) { Theme.Round(g, c, x, y + 6, 3, RH - 12, 1.5f); }

        /// <summary>Etiqueta BOX terminando em "right".</summary>
        public static void Box(Graphics g, float right, float y) { Theme.Chip(g, "BOX", Theme.Yellow, Color.FromArgb(36, 26, 0), right - 36, y + 7, 36, 16); }

        /// <summary>Barra fina de progresso.</summary>
        public static void Track(Graphics g, float x, float y, float w, float h, float frac, Color col)
        {
            Theme.Round(g, TrackBg, x, y, w, h, h / 2);
            frac = Math.Max(0, Math.Min(1, frac));
            if (frac > 0.001f) Theme.Round(g, col, x, y, Math.Max(h, w * frac), h, h / 2);
        }

        /// <summary>Bloco pequeno de fundo (etiquetas, células).</summary>
        public static void Cell(Graphics g, float x, float y, float w, float h) { Theme.Round(g, Color.FromArgb(18, 255, 255, 255), x, y, w, h, 6); }

        /// <summary>"RÓTULO valor" centralizado numa célula: rótulo apagado, valor em destaque.</summary>
        public static void LabelValue(Graphics g, string label, string val, float x, float y, float w, float h)
        {
            Font lf = Theme.S(13), vf = Theme.SB(13.5f);
            float lw = Theme.Measure(label, lf), vw = Theme.Measure(val, vf), tot = lw + 5 + vw, sx = x + (w - tot) / 2;
            Theme.Txt(g, label, lf, Theme.Dim, sx, y, lw + 2, h, -1);
            Theme.Txt(g, val, vf, Theme.Text, sx + lw + 5, y, vw + 2, h, -1);
        }
    }
}
