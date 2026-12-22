using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ CLASSIFICAÇÃO DA TV
    /// <summary>
    /// Classificação da transmissão (chave "tv_torre", mantida para não perder posição e opções do overlay.ini).
    /// Desde a 2.6 é só o quadro completo (nome, carro, diferença, melhor volta, inválidas), com os 12 primeiros por
    /// padrão: a torre compacta repetia a lista de posições do próprio jogo. O atalho do resultado mostra ou esconde.
    /// A torre compacta antiga está em versoes\2.5-antes-da-classificacao-unica.zip.
    /// </summary>
    public sealed class TvTowerPainter : TvPainter
    {
        readonly TvResultPainter board = new TvResultPainter();
        public TvTowerPainter() : base("tv_torre", "TV: Classificação", 0.012f, 0.03f) { Hz = 4; }

        // a borda de baixo muda quantos pilotos aparecem
        public override bool CanHeighten { get { return true; } }
        public override string RowsKey { get { return TvResultPainter.RowsKeyName; } }
        public override int RowsDefault { get { return TvResultPainter.RowsDefault12; } }
        public override int RowsMin { get { return 5; } }
        public override int RowsMax { get { return 24; } }

        public override bool HasContent(Ctx c) { return Live(c) && c.B.Resultado; }
        readonly TvTimesPainter times = new TvTimesPainter();
        /// <summary>Desde a 2.8 o padrão é só Melhor e Última volta (ao lado da lista do jogo); o quadro completo é opção.</summary>
        static bool Full(Ctx c) { return c.Cfg.GetB("tv_torre", "quadro_completo", false); }
        public override SizeF Measure(Ctx c) { return Full(c) || !Live(c) ? board.Measure(c) : times.Measure(c, c.B.Lista.Count); }
        public override void Paint(Graphics g, Ctx c) { if (Full(c) || !Live(c)) board.Paint(g, c); else times.Paint(g, c, c.B); }
    }
}
