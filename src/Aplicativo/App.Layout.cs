using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AMS2Overlay
{
    sealed partial class App
    {
        /// <summary>
        /// Primeira vez com a escala pelo monitor: o widget que fica na metade direita (ou de baixo) da tela cresce para
        /// a esquerda (ou para cima), mantendo a borda direita (ou de baixo) onde estava, para não sair da tela.
        /// </summary>
        /// <summary>
        /// Nova posição de um widget que cresce k vezes: amplia a partir do canto (ou do meio da borda) da tela no terço em
        /// que ele está. Widgets do mesmo canto crescem juntos, como o layout ampliado: empilhados continuam empilhados.
        /// </summary>
        internal static Point AnchorScale(Rectangle scr, float x, float y, float w0, float h0, float k)
        {
            PointF a = Anchor(scr, x, y, w0, h0);
            return new Point((int)Math.Round(a.X + (x - a.X) * k), (int)Math.Round(a.Y + (y - a.Y) * k));
        }

        /// <summary>Ponto de ampliação: canto, meio da borda ou centro da tela, conforme o terço onde está o centro do retângulo.</summary>
        static PointF Anchor(Rectangle scr, float x, float y, float w0, float h0)
        {
            float cx = x + w0 / 2 - scr.Left, cy = y + h0 / 2 - scr.Top;
            return new PointF(scr.Left + (cx < scr.Width / 3f ? 0 : (cx > scr.Width * 2 / 3f ? scr.Width : scr.Width / 2f)),
                              scr.Top + (cy < scr.Height / 3f ? 0 : (cy > scr.Height * 2 / 3f ? scr.Height : scr.Height / 2f)));
        }

        /// <summary>
        /// Novas posições de vários widgets que crescem k vezes. Widgets encostados (a menos de 40 px) formam um grupo, e o
        /// grupo inteiro é ampliado a partir do mesmo ponto (canto ou meio da borda do terço onde está o centro do grupo):
        /// pedais em cima do painel continuam em cima do painel, uma pilha no canto continua uma pilha.
        /// </summary>
        internal static Point[] AnchorScaleAll(Rectangle scr, RectangleF[] r, float k)
        {
            int n = r.Length;
            int[] grp = new int[n];
            for (int i = 0; i < n; i++) grp[i] = i;
            Func<int, int> find = null;
            find = i => grp[i] == i ? i : (grp[i] = find(grp[i]));
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    RectangleF a = r[i]; a.Inflate(40, 40);
                    if (a.IntersectsWith(r[j])) grp[find(i)] = find(j);
                }
            Point[] res = new Point[n];
            for (int i = 0; i < n; i++)
            {
                RectangleF box = RectangleF.Empty;
                for (int j = 0; j < n; j++) if (find(j) == find(i)) box = box.IsEmpty ? r[j] : RectangleF.Union(box, r[j]);
                PointF a = Anchor(scr, box.X, box.Y, box.Width, box.Height); // ponto de ampliação do grupo
                res[i] = new Point((int)Math.Round(a.X + (r[i].X - a.X) * k), (int)Math.Round(a.Y + (r[i].Y - a.Y) * k));
            }
            return res;
        }

        bool migrateV2; // primeira vez com o visual 2.0: os widgets mudaram de tamanho e o layout se reacomoda

        /// <summary>Tamanho de cada widget no visual antigo (escala 1), para reacomodar o layout na troca para o 2.0.</summary>
        internal static readonly Dictionary<string, SizeF> OldSize = new Dictionary<string, SizeF> {
            { "relativo", new SizeF(360, 201) }, { "classificacao", new SizeF(500, 378) }, { "pedais", new SizeF(300, 120) }, { "painel", new SizeF(330, 112) },
            { "pneus", new SizeF(268, 198) }, { "combustivel", new SizeF(256, 154) }, { "delta", new SizeF(360, 132) }, { "sessao", new SizeF(380, 56) },
            { "bandeira", new SizeF(340, 48) }, { "carro", new SizeF(256, 114) }, { "clima", new SizeF(340, 247) },
            { "tv_torre", new SizeF(300, 545) }, { "tv_sessao", new SizeF(450, 52) }, { "tv_piloto", new SizeF(1020, 92) }, { "tv_batalha", new SizeF(400, 116) },
            { "tv_mapa", new SizeF(340, 200) }, { "tv_eventos", new SizeF(440, 64) } };

        /// <summary>
        /// Reacomoda o layout na primeira execução do visual 2.0. Cada widget mantém a borda (ou o centro) do terço da tela
        /// em que estava; depois, os que estavam empilhados voltam a ter o mesmo espaço entre si. O delta, que ficava
        /// atrás do clima, vai para o centro do topo. Devolve as novas posições (x, y) na ordem de "old".
        /// </summary>
        internal static Point[] ReflowV2(Rectangle scr, string[] keys, RectangleF[] old, SizeF[] now)
        {
            int n = old.Length;
            RectangleF[] r = new RectangleF[n];
            // o delta só vai para o centro do topo se estava escondido atrás do clima
            int iDelta = Array.IndexOf(keys, "delta"), iClima = Array.IndexOf(keys, "clima");
            bool hidden = iDelta >= 0 && iClima >= 0 && old[iDelta].IntersectsWith(old[iClima]);
            for (int i = 0; i < n; i++)
            {
                float cx = old[i].X + old[i].Width / 2 - scr.Left, cy = old[i].Y + old[i].Height / 2 - scr.Top;
                float x = old[i].X, y = old[i].Y;
                if (cx > scr.Width * 2 / 3f) x += old[i].Width - now[i].Width; else if (cx > scr.Width / 3f) x += (old[i].Width - now[i].Width) / 2;
                if (cy > scr.Height * 2 / 3f) y += old[i].Height - now[i].Height; else if (cy > scr.Height / 3f) y += (old[i].Height - now[i].Height) / 2;
                if (keys[i] == "delta" && hidden) { x = scr.Left + (scr.Width - now[i].Width) / 2; y = scr.Top + scr.Height * 0.012f; }
                r[i] = new RectangleF(x, y, now[i].Width, now[i].Height);
            }
            // pilhas: A logo acima de B (mesma coluna, até 60 px de espaço) continuam com o mesmo espaço
            List<int[]> pairs = new List<int[]>();
            for (int a = 0; a < n; a++)
                for (int b = 0; b < n; b++)
                {
                    if (a == b || (hidden && (a == iDelta || b == iDelta))) continue;
                    float gap = old[b].Top - old[a].Bottom;
                    float ov = Math.Min(old[a].Right, old[b].Right) - Math.Max(old[a].Left, old[b].Left);
                    if (gap >= -4 && gap <= 60 && ov > Math.Min(old[a].Width, old[b].Width) * 0.5f) pairs.Add(new[] { a, b });
                }
            float mid = scr.Top + scr.Height / 2f;
            // metade de baixo: de baixo para cima, o de cima encosta no de baixo; metade de cima: o contrário
            pairs.Sort((p, q) => old[q[1]].Top.CompareTo(old[p[1]].Top));
            foreach (int[] p in pairs)
                if (old[p[1]].Top >= mid) r[p[0]].Y = r[p[1]].Top - (old[p[1]].Top - old[p[0]].Bottom) - r[p[0]].Height;
            pairs.Sort((p, q) => old[p[0]].Top.CompareTo(old[q[0]].Top));
            foreach (int[] p in pairs)
                if (old[p[1]].Top < mid) r[p[1]].Y = r[p[0]].Bottom + (old[p[1]].Top - old[p[0]].Bottom);
            Point[] res = new Point[n];
            for (int i = 0; i < n; i++) res[i] = new Point((int)Math.Round(r[i].X), (int)Math.Round(r[i].Y));
            return res;
        }

        void MigrateV2()
        {
            migrateV2 = false;
            foreach (string grp in new[] { "piloto", "transmissao" })
            {
                List<OverlayWindow> ws = new List<OverlayWindow>();
                List<RectangleF> old = new List<RectangleF>();
                List<SizeF> now = new List<SizeF>();
                foreach (OverlayWindow w in wins)
                {
                    SizeF o;
                    if (w.P.Group != grp || !cfg.GetB(w.P.Key, "ativo", w.P.DefOn) || !OldSize.TryGetValue(w.P.Key, out o)) continue;
                    try
                    {
                        float sc = w.Scale(ctx);
                        SizeF m = w.P.Measure(ctx);
                        old.Add(new RectangleF(cfg.GetI(w.P.Key, "x", w.Left), cfg.GetI(w.P.Key, "y", w.ContentTop), o.Width * sc, o.Height * sc));
                        now.Add(new SizeF(m.Width * sc, m.Height * sc));
                        ws.Add(w);
                    }
                    catch { }
                }
                Point[] pos = ReflowV2(Screen.PrimaryScreen.Bounds, ws.ConvertAll(w => w.P.Key).ToArray(), old.ToArray(), now.ToArray());
                for (int i = 0; i < ws.Count; i++) MoveWidget(ws[i], pos[i].X, pos[i].Y, false);
            }
            cfg.Save();
        }

        void MigrateBase()
        {
            migrateBase = false;
            List<OverlayWindow> ws = new List<OverlayWindow>();
            List<RectangleF> rs = new List<RectangleF>();
            float k = 1;
            foreach (OverlayWindow w in wins)
            {
                try
                {
                    SizeF s = w.P.Measure(ctx);
                    float sc1 = w.Scale(ctx), sc0 = sc1 / w.BaseScale(ctx);
                    k = sc1 / sc0;
                    rs.Add(new RectangleF(cfg.GetI(w.P.Key, "x", w.Left), cfg.GetI(w.P.Key, "y", w.ContentTop), s.Width * sc0, s.Height * sc0));
                    ws.Add(w);
                }
                catch { }
            }
            if (Math.Abs(k - 1) < 0.01f) return;
            // agrupa por modo (pilotagem / TV), só entre os widgets ligados; os desligados crescem sozinhos
            foreach (string grp in new[] { "piloto", "transmissao" })
            {
                List<int> idx = new List<int>();
                for (int i = 0; i < ws.Count; i++) if (ws[i].P.Group == grp && cfg.GetB(ws[i].P.Key, "ativo", ws[i].P.DefOn)) idx.Add(i);
                Point[] np = AnchorScaleAll(Screen.PrimaryScreen.Bounds, idx.ConvertAll(i => rs[i]).ToArray(), k);
                for (int j = 0; j < idx.Count; j++) MoveWidget(ws[idx[j]], np[j].X, np[j].Y, false);
            }
            for (int i = 0; i < ws.Count; i++)
                if (!cfg.GetB(ws[i].P.Key, "ativo", ws[i].P.DefOn))
                {
                    Point p = AnchorScale(Screen.PrimaryScreen.Bounds, rs[i].X, rs[i].Y, rs[i].Width, rs[i].Height, k);
                    MoveWidget(ws[i], p.X, p.Y, false);
                }
            cfg.Save();
        }
        // aviso rápido na tela (retorno dos atalhos)
        readonly ToastPainter toastP = new ToastPainter();
        OverlayWindow toastW;
        double toastUntil;
        bool toastDirty;

        /// <summary>Chaves do overlay.ini (por widget) que dizem em que sessões ele aparece.</summary>
        internal const string SessTreino = "sessao_treino", SessQuali = "sessao_classificacao", SessCorrida = "sessao_corrida";

        /// <summary>
        /// Atalho "restaurar": volta ao normal e mostra todos os widgets, sem alternar (sempre mostra). Encerra qualquer
        /// demonstração (dados reais do jogo), volta ao modo piloto, desfaz o "ocultar tudo" e devolve à posição padrão o
        /// widget que estiver fora de todas as telas. As outras posições e os widgets desligados no painel ficam como estão.
        /// Mostra os widgets por 4 s mesmo fora da pista, para ver que voltaram.
        /// </summary>
        internal void RestoreView()
        {
            if (TvDemo) SetTvDemo(false);
            if (demoMode) SetDemo(false);
            if (Mode != "piloto") SetMode("piloto");
            showAll = true;
            Rectangle[] screens = Array.ConvertAll(Screen.AllScreens, s => s.Bounds);
            int moved = 0;
            foreach (OverlayWindow w in wins)
            {
                Size sz = WidgetSize(w);
                Rectangle r = new Rectangle(cfg.GetI(w.P.Key, "x", w.Left), cfg.GetI(w.P.Key, "y", w.ContentTop), sz.Width, sz.Height);
                if (!OnAnyScreen(r, screens)) { ResetPosition(w, false); moved++; }
            }
            if (moved > 0) cfg.Save();
            forceShowUntil = sw.Elapsed.TotalSeconds + 4;
            Refresh();
        }

        /// <summary>O retângulo aparece em alguma tela (pelo menos 40 x 20 px visíveis)?</summary>
        internal static bool OnAnyScreen(Rectangle r, Rectangle[] screens)
        {
            foreach (Rectangle s in screens)
            {
                Rectangle i = Rectangle.Intersect(s, r);
                if (i.Width >= 40 && i.Height >= 20) return true;
            }
            return false;
        }

        internal void ResetPositions()
        {
            foreach (OverlayWindow w in wins) ResetPosition(w, false);
            cfg.Save();
        }

        internal void ResetPosition(OverlayWindow w, bool save)
        {
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            MoveWidget(w, scr.Left + (int)(scr.Width * w.P.DefX), scr.Top + (int)(scr.Height * w.P.DefY), save);
        }

        /// <summary>Move o widget (x, y = canto superior esquerdo do conteúdo) e grava no overlay.ini.</summary>
        internal void MoveWidget(OverlayWindow w, int x, int y, bool save)
        {
            w.PlaceContent(x, y);
            cfg.Set(w.P.Key, "x", x); cfg.Set(w.P.Key, "y", y);
            if (save) cfg.Save();
        }

        /// <summary>Tamanho do widget na tela (px), mesmo se ainda não foi desenhado.</summary>
        internal Size WidgetSize(OverlayWindow w)
        {
            try
            {
                if (ctx.D != null)
                {
                    SizeF s = w.P.Measure(ctx);
                    float sc = w.Scale(ctx);
                    return new Size((int)Math.Ceiling(s.Width * sc), (int)Math.Ceiling(s.Height * sc));
                }
            }
            catch { }
            return new Size(Math.Max(60, w.Width), Math.Max(30, w.Height));
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    }
}
