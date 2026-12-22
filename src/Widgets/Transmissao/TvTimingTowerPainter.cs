using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ TORRE (v5.2)
    /// <summary>
    /// A torre do OBS (torre.html) desenhada na tela: título da copa e volta/tempo em cima, faixa da bandeira, a
    /// diferença alternando Intervalo e Diferença para o líder (opção transmissao.torre_gap), coluna Última, ▲▼ desde a
    /// largada, punição, número, BOX/ABANDONO/DSQ e a linha de quem sobe ou desce acesa em verde ou vermelho por 4 s.
    /// Largura pelo conteúdo, como a do OBS. Começa desligada; a TV: Classificação continua como estava.
    /// </summary>
    public sealed class TvTimingTowerPainter : TvPainter
    {
        const float TOP = 40, FLAG = 4, MODE = 24, RH = 32, G = 8, PADR = 12, XNAME = 54, TRI = 10, ARROW = 12, DOT = 8, ULT = 72, MINGAP = 70;
        public TvTimingTowerPainter() : base("tv_cronometragem", "TV: Torre", 0.012f, 0.12f) { Hz = 10; }

        sealed class Move { public bool Up; public double Until; }
        readonly Dictionary<int, uint> lastPos = new Dictionary<int, uint>();
        readonly Dictionary<int, Move> moves = new Dictionary<int, Move>();

        static bool Head(Ctx c) { return c.Cfg.GetB("tv_cronometragem", "cabecalho", true); }
        static bool Last(Ctx c) { return c.Cfg.GetB("tv_cronometragem", "ultima", true); }
        static int MaxRows(Ctx c) { return Math.Max(5, Math.Min(30, c.Cfg.GetI("tv_cronometragem", "linhas", 24))); }
        static int Rows(Ctx c) { return Live(c) ? Math.Min(MaxRows(c), c.B.Lista.Count) : 10; }
        static bool Gains(Ctx c) { return Live(c) && c.B.Corrida && c.B.Posicoes; }
        static string Who(Ctx c, BCar b) { return (c.B.Siglas ? b.Sigla : b.Nome) ?? ""; }
        static string GainText(int g) { return g > 0 ? g.ToString(CI) : (g < 0 ? (-g).ToString(CI) : "–"); }

        /// <summary>Intervalo ou diferença para o líder; com "alternar", troca a cada 8 s (como o OBS).</summary>
        static bool LeaderMode(Ctx c)
        {
            if (!c.B.Corrida) return true;
            string m = c.B.TorreModo;
            if (m == "alternar") return (Environment.TickCount / 8000) % 2 != 0;
            return m == "lider";
        }

        static string ModeTitle(Ctx c) { return !c.B.Corrida ? "MELHOR VOLTA" : (LeaderMode(c) ? "DIFERENÇA PARA O LÍDER" : "INTERVALO"); }

        static string GapText(Ctx c, BCar b, int k, bool leader)
        {
            if (b.Estado == "box") return "BOX";
            if (b.Estado == "abandono") return "ABANDONO";
            if (b.Estado == "desclassificado") return "DSQ";
            if (k == 0 && c.B.Corrida) return "LÍDER";
            return Bonito(leader ? b.Gap : b.Int);
        }

        /// <summary>O que vem logo depois do nome em cada linha: número, punição e posições ganhas.</summary>
        float After(Ctx c, BCar b, bool gains)
        {
            float w = 0;
            if (!string.IsNullOrEmpty(b.Numero)) w += G + Theme.Measure("#" + b.Numero, Theme.S(13));
            if (b.Punicao.Length > 0) w += G + Theme.Measure(b.Punicao, Theme.SB(12)) + 12;
            if (gains && b.Ganho.HasValue) w += G + (b.Ganho.Value == 0 ? Theme.Measure("–", Theme.SB(13)) : TRI + 4 + Theme.Measure(GainText(b.Ganho.Value), Theme.SB(13)));
            return w;
        }

        float GapW(Ctx c)
        {
            float w = MINGAP;
            int rows = Rows(c);
            for (int k = 0; k < rows; k++)
            {
                BCar b = c.B.Lista[k];
                // mede as duas diferenças: o quadro não muda de largura quando elas se alternam
                w = Math.Max(w, Theme.Measure(GapText(c, b, k, true), Theme.M(16)));
                w = Math.Max(w, Theme.Measure(GapText(c, b, k, false), Theme.M(16)));
            }
            return w;
        }

        bool AnyPurple(Ctx c) { int rows = Rows(c); for (int k = 0; k < rows; k++) if (c.B.Lista[k].MelhorSessao) return true; return false; }

        float Width(Ctx c)
        {
            if (!Live(c)) return 320;
            bool gains = Gains(c);
            float left = 0;
            int rows = Rows(c);
            for (int k = 0; k < rows; k++)
            {
                BCar b = c.B.Lista[k];
                left = Math.Max(left, Math.Min(260, Theme.Measure(Who(c, b), Theme.SB(17))) + After(c, b, gains));
            }
            float right = G + ARROW + (AnyPurple(c) ? G + DOT : 0) + G + GapW(c) + (Last(c) ? G + ULT : 0) + PADR;
            float w = XNAME + left + right;
            if (Head(c)) w = Math.Max(w, Theme.Measure(Upper(c.B.Titulo), Theme.SB(13)) + 190);
            w = Math.Max(w, 14 + Theme.Measure(ModeTitle(c), Theme.SB(11)) + (Last(c) ? G + ULT : 0) + PADR);
            return (float)Math.Ceiling(Math.Max(220, w));
        }

        float Height(Ctx c) { return (Head(c) ? TOP : 0) + FLAG + MODE + Rows(c) * RH; }
        public override SizeF Measure(Ctx c) { return new SizeF(Width(c), Height(c)); }

        public override void Tick(Ctx c)
        {
            if (!Live(c)) { lastPos.Clear(); moves.Clear(); return; }
            foreach (BCar b in c.B.Lista)
            {
                uint p0;
                if (lastPos.TryGetValue(b.I, out p0) && p0 != b.Pos && c.B.Corrida) moves[b.I] = new Move { Up = b.Pos < p0, Until = c.Time + 4 };
                lastPos[b.I] = b.Pos;
            }
        }

        public override void Paint(Graphics g, Ctx c)
        {
            float W = Width(c), H = Height(c);
            if (!Live(c)) { Placeholder(g, c, W, H, "TORRE (aguardando dados)"); return; }
            BModel m = c.B;
            Color acc = Acc(c);
            float y = 0;
            if (Head(c))
            {
                Theme.Fill(g, Color.FromArgb(245, 32, 36, 46), 0, 0, W, TOP);
                Theme.Fill(g, acc, 0, 0, 4, TOP);
                Theme.Txt(g, Upper(m.Titulo), Theme.SB(13), Theme.Text, 18, 0, W - 180, TOP, -1);
                Progress(g, m, W - 14, 0, TOP, 20);
                y = TOP;
            }
            FlagStrip(g, m.Bandeira == "" ? "verde" : m.Bandeira, 0, y, W, FLAG);
            y += FLAG;
            bool leader = LeaderMode(c), last = Last(c), gains = Gains(c), purple = AnyPurple(c);
            float gapW = GapW(c);
            float xUlt = W - PADR - ULT, xGap = (last ? xUlt - G : W - PADR) - gapW, xDot = xGap - G - DOT, xArrow = (purple ? xDot : xGap) - G - ARROW;
            Theme.Fill(g, Theme.Solid, 0, y, W, MODE);
            Font cap = Theme.SB(11);
            Theme.Txt(g, ModeTitle(c), cap, Theme.Dim, 14, y + 1, xGap + gapW - 14, MODE, 1);
            if (last) Theme.Txt(g, "ÚLTIMA", cap, Theme.Dim, xUlt, y + 1, ULT, MODE, 1);
            Theme.Fill(g, Color.FromArgb(20, 255, 255, 255), 0, y + MODE - 1, W, 1);
            y += MODE;

            int rows = Rows(c);
            for (int k = 0; k < rows; k++)
            {
                BCar b = m.Lista[k];
                bool focus = b.I == m.Foco, fora = b.Fora;
                Move mv; bool moving = moves.TryGetValue(b.I, out mv) && mv.Until > c.Time;
                Theme.Fill(g, Theme.Solid, 0, y, W, RH);
                if (moving) Theme.Fill(g, mv.Up ? Color.FromArgb(31, 62, 214, 120) : Color.FromArgb(26, 246, 72, 72), 0, y, W, RH);
                if (focus) Theme.Fill(g, Theme.WithAlpha(acc, 77), 0, y, W, RH);
                Theme.Fill(g, Color.FromArgb(10, 255, 255, 255), 0, y + RH - 1, W, 1);
                Color pb = focus ? acc : (b.Pos == 1 ? Gold : PosBg);
                PosBlock(g, b.Pos, 0, y, RH, pb, focus ? Theme.On(acc) : (b.Pos == 1 ? GoldInk : Theme.Text));
                Theme.Fill(g, b.Cor, 44, y + 7, 4, RH - 14);
                int alpha = fora ? 115 : 255;
                string who = Who(c, b);
                Font nf = Theme.SB(17);
                float nw = Math.Min(260, Theme.Measure(who, nf));
                Theme.Txt(g, who, nf, Color.FromArgb(alpha, Theme.Text), XNAME, y, nw + 2, RH, -1);
                float x = XNAME + nw;
                if (!string.IsNullOrEmpty(b.Numero))
                {
                    string n = "#" + b.Numero; float w = Theme.Measure(n, Theme.S(13));
                    Theme.Txt(g, n, Theme.S(13), Theme.Dim, x + G, y + 1, w + 2, RH, -1); x += G + w;
                }
                if (b.Punicao.Length > 0)
                {
                    Color tb, tf; TvPenaltyPainter.Colors(b.Punicao, out tb, out tf);
                    float tw = Theme.Measure(b.Punicao, Theme.SB(12)) + 12;
                    Theme.Chip(g, b.Punicao, tb, tf, x + G, y + 8, tw, 16); x += G + tw;
                }
                if (gains && b.Ganho.HasValue) x += G + PaintGain(g, b.Ganho.Value, x + G, y);
                if (moving)
                {
                    float cx = xArrow + ARROW / 2f, cy = y + RH / 2f;
                    PointF[] tri = mv.Up ? new[] { new PointF(cx - 6, cy + 4), new PointF(cx + 6, cy + 4), new PointF(cx, cy - 4) }
                                         : new[] { new PointF(cx - 6, cy - 4), new PointF(cx + 6, cy - 4), new PointF(cx, cy + 4) };
                    Fill(g, mv.Up ? Theme.Green : Theme.Red, tri);
                }
                if (b.MelhorSessao) Theme.Ellipse(g, Theme.Purple, xDot, y + RH / 2f - DOT / 2f, DOT, DOT);
                string gt = GapText(c, b, k, leader);
                bool box = b.Estado == "box";
                Font gf = box || fora ? Theme.SB(fora ? 13 : 15) : Theme.M(16);
                Color gc = box ? Theme.Yellow : (fora ? Theme.Red : Theme.Text);
                Theme.Txt(g, gt, gf, Color.FromArgb(alpha, gc), xGap, y, gapW, RH, 1);
                if (last)
                {
                    string lt = string.IsNullOrEmpty(b.Ultima) ? "-" : b.Ultima;
                    Color lc = b.UltimaTipo == "roxo" ? Theme.Purple : (b.UltimaTipo == "verde" ? Theme.Green : Theme.Dim);
                    Theme.Txt(g, lt, Theme.M(16), Color.FromArgb(alpha, lc), xUlt, y, ULT, RH, 1);
                }
                y += RH;
            }
        }

        static void Fill(Graphics g, Color col, PointF[] pts)
        {
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush br = new SolidBrush(col)) g.FillPolygon(br, pts);
            g.SmoothingMode = sm;
        }

        /// <summary>▲ verde com o número, ▼ vermelho, ou "–" apagado; devolve a largura.</summary>
        static float PaintGain(Graphics g, int gain, float x, float y)
        {
            Font f = Theme.SB(13);
            if (gain == 0) { Theme.Txt(g, "–", f, Theme.Faint, x, y, 20, RH, -1); return Theme.Measure("–", f); }
            Color col = gain > 0 ? Theme.Green : Theme.Red;
            float cy = y + RH / 2f;
            Fill(g, col, gain > 0 ? new[] { new PointF(x, cy + 4), new PointF(x + TRI, cy + 4), new PointF(x + TRI / 2f, cy - 4) }
                                  : new[] { new PointF(x, cy - 4), new PointF(x + TRI, cy - 4), new PointF(x + TRI / 2f, cy + 4) });
            string t = GainText(gain);
            Theme.Txt(g, t, f, col, x + TRI + 4, y, 40, RH, -1);
            return TRI + 4 + Theme.Measure(t, f);
        }
    }
}
