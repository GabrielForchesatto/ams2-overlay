using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ RESULTADO / CLASSIFICAÇÃO COMPLETA
    public sealed class TvResultPainter : TvPainter
    {
        const float HEAD = 74, CAP = 26, RH = 32, PITCH = RH + GAPY, GAP = 18, PAD = 16;
        /// <summary>Largura máxima da coluna do nome: um nome muito longo é cortado em vez de alargar o quadro todo.</summary>
        const float MAXNAME = 240;
        public TvResultPainter() : base("tv_resultado", "TV: Classificação completa", 0.27f, 0.12f) { Hz = 4; }

        /// <summary>Quantos pilotos aparecem (opção da Classificação da TV, chave tv_torre): 12 por padrão (pedido do autor).</summary>
        public const string RowsKeyName = "linhas_quadro";
        public const int RowsDefault12 = 18; // v4.3: padrão do layout do autor
        int Rows(Ctx c)
        {
            int max = Math.Max(5, Math.Min(24, c.Cfg.GetI("tv_torre", RowsKeyName, RowsDefault12)));
            return Live(c) ? Math.Min(max, c.B.Lista.Count) : 10;
        }
        public override bool HasContent(Ctx c) { return Live(c) && c.B.Resultado; }

        /// <summary>v5.1: piloto como sigla de 3 letras ("sigla", padrão) ou nome inteiro ("nome"); o atalho sigla_nome troca.</summary>
        public const string NameKey = "nome_piloto";
        public static bool Siglas(Config cfg) { return cfg.Get("tv_torre", NameKey, "sigla") != "nome"; }
        static string Who(Ctx c, BCar b) { return (Siglas(c.Cfg) ? b.Sigla : b.Nome) ?? ""; }
        /// <summary>v5.1: posições ganhas e perdidas desde a largada, só na corrida.</summary>
        static bool ShowGain(Ctx c, BModel m) { return m.Corrida && c.Cfg.GetB("tv_torre", "posicoes", true); }
        static string GainText(int? g) { return g.HasValue && g.Value != 0 ? Math.Abs(g.Value).ToString(CultureInfo.InvariantCulture) : "–"; }

        /// <summary>
        /// Colunas na largura do conteúdo (maior texto da coluna, ou o título dela) com espaço fixo entre elas: o quadro
        /// fica só do tamanho necessário e cobre menos da corrida. Carro igual para todos (monomarca): a coluna some e o
        /// carro vai para a linha de baixo do título.
        /// </summary>
        sealed class Cols { public float Name, Tag, Gain, Car, Laps, Dif, Best, Stops, Inv, W; public bool ShowCar; public string OneCar; }
        const float TRI = 10; // largura da flecha de posições

        /// <summary>v5.2: igual ao resultado do OBS (ABANDONO por extenso; no treino o P1 mostra o tempo dele).</summary>
        static string Dif(BModel m, BCar car, int k, bool race)
        {
            if (car.Fora) return car.Estado == "abandono" ? "ABANDONO" : "DSQ";
            if (k == 0 && !race) return string.IsNullOrEmpty(car.Melhor) ? "-" : car.Melhor;
            return Bonito(k == 0 ? (m.Finalizada ? "VENCEDOR" : "LÍDER") : car.Gap);
        }

        static string BoardTitle(BModel m) { return m.Finalizada ? "RESULTADO FINAL" : (m.Corrida ? "CLASSIFICAÇÃO" : "TEMPOS"); }

        Cols Layout(Ctx c)
        {
            Cols L = new Cols();
            if (!Live(c)) { L.W = 600; return L; }
            BModel m = c.B; bool race = m.Corrida; int rows = Rows(c);
            Font fn = Theme.S(17), fc = Theme.S(14.5f), fm = Theme.M(16), fsb = Theme.SB(14), cap = Theme.SB(12);
            float name = Theme.Measure("PILOTO", cap), car = Theme.Measure("CARRO", cap), laps = Theme.Measure("VOLTAS", cap),
                  dif = Theme.Measure("DIFERENÇA", cap), best = Theme.Measure("MELHOR VOLTA", cap), stops = Theme.Measure("PARADAS", cap);
            bool inv = c.Cfg.GetB("tv_torre", "invalidas", true); // voltas invalidadas na sessão (v2.4), para a organização
            string one = null; bool same = true, tag = false, gain = ShowGain(c, m); float gw = 0;
            for (int k = 0; k < rows; k++)
            {
                BCar b = m.Lista[k];
                name = Math.Max(name, Theme.Measure(Who(c, b), fn));
                if (gain) gw = Math.Max(gw, TRI + 4 + Theme.Measure(GainText(b.Ganho), fsb));
                car = Math.Max(car, Theme.Measure(b.Carro ?? "", fc));
                laps = Math.Max(laps, Theme.Measure(b.Completas.ToString(CI), fm));
                dif = Math.Max(dif, Theme.Measure(Dif(m, b, k, race), b.Fora || (k == 0 && race) ? fsb : fm));
                stops = Math.Max(stops, Theme.Measure(b.Paradas.ToString(CI), fm));
                best = Math.Max(best, Theme.Measure(b.Melhor == "" ? "-" : b.Melhor ?? "-", fm));
                if (b.Punicao.Length > 0) tag = true;
                if (one == null) one = b.Carro ?? ""; else if (b.Carro != one) same = false;
            }
            L.ShowCar = !same;
            L.OneCar = same ? one : null;
            L.Tag = tag && c.Cfg.GetB("tv_torre", "punicoes", true) ? 46 : 0; L.Name = Math.Min(MAXNAME, name + 4) + L.Tag; L.Gain = gain ? gw + 2 : 0; L.Inv = inv ? Theme.Measure("INVÁLIDAS", cap) + 4 : 0; L.Car = L.ShowCar ? car + 4 : 0; L.Laps = race ? laps + 4 : 0; L.Dif = dif + 4; L.Best = best + 4; L.Stops = race ? stops + 4 : 0;
            float cols = 54 + L.Name + GAP + (gain ? L.Gain + GAP : 0) + (L.ShowCar ? L.Car + GAP : 0) + (race ? L.Laps + GAP : 0) + L.Dif + GAP + L.Best + (race ? GAP + L.Stops : 0) + (inv ? GAP + L.Inv : 0) + PAD;
            string sub = Sub(m, L);
            float head = Math.Max(Theme.Measure(BoardTitle(m), Theme.SB(28)) + Theme.Measure(Upper(m.Titulo), Theme.SB(15)) + 80, Theme.Measure(sub, Theme.S(14.5f)) + 50);
            L.W = (float)Math.Ceiling(Math.Max(cols, head));
            return L;
        }

        /// <summary>Flecha verde para cima (ganhou), vermelha para baixo (perdeu) e o número; "–" apagado na mesma posição.</summary>
        static void PaintGain(Graphics g, int gain, float x, float y)
        {
            Font f = Theme.SB(14);
            if (gain == 0) { Theme.Txt(g, "–", f, Theme.Faint, x + 1, y, 30, RH, -1); return; }
            Color col = gain > 0 ? Theme.Green : Theme.Red;
            float cy = y + RH / 2f;
            PointF[] tri = gain > 0
                ? new[] { new PointF(x, cy + 4), new PointF(x + TRI, cy + 4), new PointF(x + TRI / 2f, cy - 4) }
                : new[] { new PointF(x, cy - 4), new PointF(x + TRI, cy - 4), new PointF(x + TRI / 2f, cy + 4) };
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(col)) g.FillPolygon(b, tri);
            g.SmoothingMode = sm;
            Theme.Txt(g, GainText(gain), f, col, x + TRI + 4, y, 40, RH, -1);
        }

        static string Sub(BModel m, Cols L)
        {
            string t = Bonito(m.Tipo);
            t = t.Length > 1 ? t.Substring(0, 1) + t.Substring(1).ToLowerInvariant() : t;
            return t + "  ·  " + m.Pista + (L.OneCar != null && L.OneCar.Length > 0 ? "  ·  " + L.OneCar : "");
        }

        float Height(Ctx c) { return HEAD + GAPY + CAP + GAPY + Rows(c) * PITCH - GAPY; }
        public override SizeF Measure(Ctx c) { return new SizeF(Layout(c).W, Height(c)); }

        public override void Paint(Graphics g, Ctx c)
        {
            Cols L = Layout(c);
            float W = L.W;
            if (!Live(c)) { Placeholder(g, c, W, Height(c), "RESULTADO"); return; }
            BModel m = c.B;
            Color acc = Acc(c);
            bool race = m.Corrida;
            Theme.Fill(g, Theme.Solid, 0, 0, W, HEAD);
            Theme.Fill(g, Over, 0, 0, W, HEAD);
            Theme.Fill(g, acc, 0, 0, 6, HEAD);
            Theme.Txt(g, BoardTitle(m), Theme.SB(28), Theme.Text, 22, 10, W - 30, 36, -1);
            Theme.Txt(g, Sub(m, L), Theme.S(14.5f), Theme.Dim, 23, 44, W - 30, 22, -1);
            Theme.Txt(g, Upper(m.Titulo), Theme.SB(15), acc, W - 320, 10, 304, 36, 1);

            float xName = 54, x = xName + L.Name + GAP;
            float xGain = x; if (L.Gain > 0) x += L.Gain + GAP;
            float xCar = x; if (L.ShowCar) x += L.Car + GAP;
            float xLaps = x; if (race) x += L.Laps + GAP;
            float xDif = x; x += L.Dif + GAP;
            float xBest = x; x += L.Best + GAP;
            float xStops = x; if (race) x += L.Stops + GAP;
            float xInv = x;
            float y = HEAD + GAPY;
            Theme.Fill(g, Theme.Solid, 0, y, W, CAP);
            Font cap = Theme.SB(12);
            Theme.Txt(g, "POS", cap, Theme.Faint, 0, y, 31, CAP, 0);
            Theme.Txt(g, "PILOTO", cap, Theme.Faint, xName, y, L.Name, CAP, -1);
            if (L.ShowCar) Theme.Txt(g, "CARRO", cap, Theme.Faint, xCar, y, L.Car, CAP, -1);
            if (race) Theme.Txt(g, "VOLTAS", cap, Theme.Faint, xLaps, y, L.Laps, CAP, 1);
            Theme.Txt(g, "DIFERENÇA", cap, Theme.Faint, xDif, y, L.Dif, CAP, 1);
            Theme.Txt(g, "MELHOR VOLTA", cap, Theme.Faint, xBest, y, L.Best, CAP, 1);
            if (race) Theme.Txt(g, "PARADAS", cap, Theme.Faint, xStops, y, L.Stops, CAP, 1);
            if (L.Inv > 0) Theme.Txt(g, "INVÁLIDAS", cap, Theme.Faint, xInv, y, L.Inv, CAP, 1);
            y += CAP + GAPY;
            int rows = Rows(c);
            for (int k = 0; k < rows; k++)
            {
                BCar car = m.Lista[k];
                bool focus = car.I == m.Foco;
                Theme.Fill(g, Theme.Solid, 0, y, W, RH);
                if (focus) Theme.Fill(g, Theme.WithAlpha(acc, 70), 0, y, W, RH);
                // pódio em ouro, prata e bronze
                Color pb = car.Pos == 1 ? Gold : (car.Pos == 2 ? Silver : (car.Pos == 3 ? Bronze : PosBg));
                PosBlock(g, car.Pos, 0, y, RH, pb, car.Pos <= 3 ? GoldInk : Theme.Text);
                Theme.Fill(g, car.Cor, 44, y + 9, 3, RH - 18);
                float nw = L.Name - L.Tag;
                string who = Who(c, car);
                Font nf = Theme.Measure(who, Theme.S(17)) > nw ? Theme.N(17) : Theme.S(17); // nome longo: semicondensada antes de cortar
                Theme.Txt(g, who, nf, Theme.Text, xName, y, nw, RH, -1);
                if (L.Gain > 0 && car.Ganho.HasValue) PaintGain(g, car.Ganho.Value, xGain, y);
                if (L.Tag > 0 && car.Punicao.Length > 0) // punição de agora: DT, SG, ADV ou DSQ logo depois do nome
                {
                    Color tb, tf;
                    TvPenaltyPainter.Colors(car.Punicao, out tb, out tf);
                    float tw = Theme.Measure(car.Punicao, Theme.SB(12)) + 10;
                    Theme.Chip(g, car.Punicao, tb, tf, xName + Math.Min(nw, Theme.Measure(who, nf)) + 8, y + 8, tw, 16);
                }
                if (L.ShowCar) Theme.Txt(g, car.Carro, Theme.S(14.5f), Theme.Dim, xCar, y, L.Car, RH, -1);
                if (race) Theme.Txt(g, car.Completas.ToString(CI), Theme.M(16), Theme.Text, xLaps, y, L.Laps, RH, 1);
                Theme.Txt(g, Dif(m, car, k, race), car.Fora || (k == 0 && race) ? Theme.SB(14) : Theme.M(16), car.Fora ? Theme.Red : (k == 0 && race ? Theme.Dim : Theme.Text), xDif, y, L.Dif, RH, 1);
                Theme.Txt(g, car.Melhor == "" ? "-" : car.Melhor, Theme.M(16), car.MelhorSessao ? Theme.Purple : Theme.Text, xBest, y, L.Best, RH, 1);
                if (race) Theme.Txt(g, car.Paradas.ToString(CI), Theme.M(16), Theme.Text, xStops, y, L.Stops, RH, 1);
                if (L.Inv > 0) Theme.Txt(g, car.Invalidas.ToString(CI), Theme.M(16), car.Invalidas >= 3 ? Theme.Yellow : (car.Invalidas > 0 ? Theme.Text : Theme.Dim), xInv, y, L.Inv, RH, 1);
                y += PITCH;
            }
        }
    }
}
