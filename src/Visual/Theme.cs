using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>
    /// Sistema visual dos widgets. Tipografia DIN (Bahnschrift, vem no Windows 10/11) com números de largura fixa,
    /// painéis escuros translúcidos com contorno (legíveis sobre céu claro ou asfalto escuro) e cores com significado fixo:
    /// roxo = melhor da sessão, verde = melhor pessoal/bom, amarelo = atenção, laranja = alerta, vermelho = crítico, azul = você/informação.
    /// </summary>
    public static class Theme
    {
        // superfícies
        public static readonly Color Bg = Color.FromArgb(222, 13, 15, 19);
        public static readonly Color BgAlt = Color.FromArgb(222, 20, 23, 28);
        public static readonly Color BgHead = Color.FromArgb(235, 26, 29, 36);
        public static readonly Color Cell = Color.FromArgb(235, 30, 34, 42);       // blocos internos (pneus, setores, marcha)
        public static readonly Color Track = Color.FromArgb(170, 0, 0, 0);          // fundo de barras e gráficos
        public static readonly Color Stroke = Color.FromArgb(150, 0, 0, 0);         // contorno externo
        public static readonly Color Edge = Color.FromArgb(26, 255, 255, 255);      // brilho interno de 1 px
        // texto
        public static readonly Color Text = Color.FromArgb(242, 244, 247);
        // secundários mais claros (contraste ~7:1 e ~4,5:1 sobre o fundo escuro), para ler de relance em jogo
        public static readonly Color Dim = Color.FromArgb(172, 180, 192);
        public static readonly Color Faint = Color.FromArgb(124, 132, 145);
        // função
        public static readonly Color Accent = Color.FromArgb(28, 166, 255);
        public static readonly Color Ink = Color.FromArgb(4, 18, 29);              // texto sobre o azul
        public static readonly Color Glass = Color.FromArgb(196, 11, 13, 17);       // vidro escuro dos widgets (visual 2.0)
        public static readonly Color Solid = Color.FromArgb(242, 10, 12, 16);       // fundo sólido dos gráficos de TV
        public static readonly Color PlayerRow = Color.FromArgb(225, 9, 64, 104);
        public static readonly Color Green = Color.FromArgb(62, 214, 120);
        public static readonly Color Yellow = Color.FromArgb(255, 204, 51);
        public static readonly Color Orange = Color.FromArgb(255, 140, 40);
        public static readonly Color Red = Color.FromArgb(246, 72, 72);
        public static readonly Color Purple = Color.FromArgb(178, 102, 255);
        public static readonly Color Blue = Color.FromArgb(86, 164, 255);
        public static readonly Color Ahead = Color.FromArgb(255, 118, 104);   // carro com volta a mais que você
        public static readonly Color Behind = Color.FromArgb(104, 172, 255);  // retardatário

        // ------------------------------------------------------------ cache de desenho
        // Texto e formas que se repetem viram imagens prontas ("sprites") e são só copiadas para a tela.
        // Valores que mudam a cada quadro são desenhados direto; dígitos sempre vêm do cache de glifos.
        /// <summary>Liga os caches (desligado só na medição comparativa do --bench).</summary>
        public static bool UseCache = true;
        static float RS = 1f, OY = 0f;
        static int frame, lastTrim;
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;

        /// <summary>Chamado antes de desenhar cada widget: escala e deslocamento vertical (faixa de edição) em uso.</summary>
        public static void BeginFrame(float scale, float offsetY) { RS = scale; OY = offsetY; frame++; }

        sealed class Sprite { public Bitmap Bmp; public float OffX; public int Last; }
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        static readonly Dictionary<string, int> seen = new Dictionary<string, int>(StringComparer.Ordinal);
        static readonly Dictionary<string, float> widths = new Dictionary<string, float>(StringComparer.Ordinal);
        static readonly Dictionary<Font, string> fontKeys = new Dictionary<Font, string>(SameFont.I);
        static readonly Dictionary<string, Font> scaledFonts = new Dictionary<string, Font>(StringComparer.Ordinal);

        static string FKey(Font f)
        {
            string k;
            if (!fontKeys.TryGetValue(f, out k))
            {
                k = f.Name + "/" + f.Size.ToString(CI) + "/" + (int)f.Style + (numeric.Contains(f) ? "#" : "");
                fontKeys[f] = k;
            }
            return k;
        }

        static Font Scaled(Font f)
        {
            if (RS == 1f) return f;
            string k = FKey(f) + "@" + RS.ToString("0.###", CI);
            Font s;
            if (!scaledFonts.TryGetValue(k, out s))
            {
                s = new Font(f.Name, f.Size * RS, f.Style, GraphicsUnit.Pixel);
                if (numeric.Contains(f)) numeric.Add(s);
                scaledFonts[k] = s;
            }
            return s;
        }

        /// <summary>Só entra no cache o que aparece de novo em pouco tempo (evita guardar valores que mudam todo quadro).</summary>
        static bool Admit(string key)
        {
            int last;
            if (seen.TryGetValue(key, out last) && frame - last < 600) { seen.Remove(key); return true; }
            if (seen.Count > 5000) seen.Clear();
            seen[key] = frame;
            return false;
        }

        static void Put(string key, Sprite sp)
        {
            sprites[key] = sp;
            if (sprites.Count < 1200 || frame - lastTrim < 300) return;
            lastTrim = frame;
            List<string> old = new List<string>();
            foreach (KeyValuePair<string, Sprite> kv in sprites) if (frame - kv.Value.Last > 1800) old.Add(kv.Key);
            foreach (string k in old) { sprites[k].Bmp.Dispose(); sprites.Remove(k); }
            if (sprites.Count > 3000) { foreach (Sprite s in sprites.Values) s.Bmp.Dispose(); sprites.Clear(); }
        }

        /// <summary>Copia um sprite 1:1 para a posição (dx, dy) em pixels reais da janela.</summary>
        static void BlitDev(Graphics g, Bitmap b, int dx, int dy)
        {
            if (RS == 1f) g.DrawImage(b, new Rectangle(dx, dy - (int)Math.Round(OY), b.Width, b.Height));
            else g.DrawImage(b, new RectangleF(dx / RS, dy / RS - OY, b.Width / RS, b.Height / RS));
        }

        static Bitmap NewSprite(int w, int h, out Graphics g2)
        {
            Bitmap b = new Bitmap(Math.Max(1, w), Math.Max(1, h), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            g2 = Graphics.FromImage(b);
            Prepare(g2);
            return b;
        }

        static float TextWidth(string s, Font f)
        {
            string k = FKey(f) + "|" + s;
            float w;
            if (widths.TryGetValue(k, out w)) return w;
            if (measureG == null) { measureG = Graphics.FromImage(new Bitmap(4, 4)); measureG.TextRenderingHint = Hint; }
            w = measureG.MeasureString(s, f, 4000, StringFormat.GenericTypographic).Width;
            if (widths.Count > 8000) widths.Clear();
            widths[k] = w;
            return w;
        }

        static void TxtCached(Graphics g, string s, Font f, Color c, float x, float y, float w, float h, int align)
        {
            bool num = numeric.Contains(f);
            float tw = num ? Measure(s, f) : TextWidth(s, f);
            if (tw > w + 0.5f) { TxtDirect(g, s, f, c, x, y, w, h, align); return; } // não cabe: o GDI+ corta com reticências
            float lx = align < 0 ? x : (align == 0 ? x + (w - tw) / 2 : x + w - tw);
            int hk = (int)Math.Round(h * RS * 4);
            int dy = (int)Math.Round((y + OY) * RS);
            if (num)
            {
                string fk = FKey(f) + "|" + c.ToArgb().ToString(CI) + "|" + RS.ToString(CI) + "|" + hk.ToString(CI) + "|";
                // número que se repete (tempo de volta, posição): uma cópia só, em vez de um glifo por dígito
                string wkey = fk + "\u0002" + s;
                Sprite ws;
                if (sprites.TryGetValue(wkey, out ws) || (Admit(wkey) && (ws = NumberSprite(wkey, s, f, c, h)) != null))
                {
                    ws.Last = frame;
                    BlitDev(g, ws.Bmp, (int)Math.Round(lx * RS - ws.OffX), dy);
                    return;
                }
                Font df = null;
                float cx = lx;
                foreach (char ch in s)
                {
                    float a = Advance(f, ch);
                    if (ch != ' ')
                    {
                        string key = fk + ch;
                        Sprite sp;
                        if (!sprites.TryGetValue(key, out sp))
                        {
                            if (df == null) df = Scaled(f);
                            Graphics g2;
                            int pad = 4 + (int)Math.Ceiling(df.Size * 0.2f);
                            Bitmap b = NewSprite((int)Math.Ceiling(a * RS) + pad * 2, (int)Math.Ceiling(h * RS), out g2);
                            using (g2) g2.DrawString(ch.ToString(), df, B(c), new RectangleF(0, 0, b.Width, h * RS), Fmt(0));
                            sp = new Sprite { Bmp = b, OffX = b.Width / 2f };
                            Put(key, sp);
                        }
                        sp.Last = frame;
                        BlitDev(g, sp.Bmp, (int)Math.Round((cx + a / 2) * RS - sp.OffX), dy);
                    }
                    cx += a;
                }
                return;
            }
            string skey = FKey(f) + "|" + c.ToArgb().ToString(CI) + "|" + RS.ToString(CI) + "|" + hk.ToString(CI) + "|" + s;
            Sprite e;
            if (!sprites.TryGetValue(skey, out e))
            {
                if (!Admit(skey)) { TxtDirect(g, s, f, c, x, y, w, h, align); return; }
                Font df = Scaled(f);
                const int pad = 3;
                Graphics g2;
                Bitmap b = NewSprite((int)Math.Ceiling(tw * RS) + pad * 2 + 2, (int)Math.Ceiling(h * RS), out g2);
                using (g2) g2.DrawString(s, df, B(c), new RectangleF(pad, 0, b.Width - pad, h * RS), Fmt(-1));
                e = new Sprite { Bmp = b, OffX = pad };
                Put(skey, e);
            }
            e.Last = frame;
            BlitDev(g, e.Bmp, (int)Math.Round(lx * RS - e.OffX), dy);
        }

        static Sprite NumberSprite(string key, string s, Font f, Color c, float h)
        {
            Font df = Scaled(f);
            float tw = Measure(s, f);
            int pad = 4 + (int)Math.Ceiling(df.Size * 0.2f);
            Graphics g2;
            Bitmap b = NewSprite((int)Math.Ceiling(tw * RS) + pad * 2, (int)Math.Ceiling(h * RS), out g2);
            using (g2)
            {
                float cx = 0;
                StringFormat sf = Fmt(0);
                Brush br = B(c);
                foreach (char ch in s)
                {
                    float a = Advance(f, ch);
                    if (ch != ' ')
                    {
                        float center = (float)Math.Round(pad + (cx + a / 2) * RS);
                        g2.DrawString(ch.ToString(), df, br, new RectangleF(center - a * RS / 2 - 4, 0, a * RS + 8, h * RS), sf);
                    }
                    cx += a;
                }
            }
            Sprite sp = new Sprite { Bmp = b, OffX = pad };
            Put(key, sp);
            return sp;
        }

        /// <summary>Forma com antialiasing guardada como sprite (posição quantizada em 1/4 de pixel para ficar idêntica).</summary>
        static bool ShapeCached(Graphics g, string kind, Color c, float x, float y, float w, float h, float r, bool always)
        {
            float dx = x * RS, dy = (y + OY) * RS;
            int ix = (int)Math.Floor(dx), iy = (int)Math.Floor(dy);
            float fx = (float)Math.Round((dx - ix) * 4) / 4f, fy = (float)Math.Round((dy - iy) * 4) / 4f;
            if (fx >= 1) { ix++; fx = 0; }
            if (fy >= 1) { iy++; fy = 0; }
            string key = kind + "|" + c.ToArgb().ToString(CI) + "|" + (w * RS).ToString("0.##", CI) + "|" + (h * RS).ToString("0.##", CI) + "|" +
                         (r * RS).ToString("0.##", CI) + "|" + fx.ToString(CI) + "|" + fy.ToString(CI);
            Sprite sp;
            if (!sprites.TryGetValue(key, out sp))
            {
                if (!always && !Admit(key)) return false;
                Graphics g2;
                Bitmap b = NewSprite((int)Math.Ceiling(fx + w * RS) + 2, (int)Math.Ceiling(fy + h * RS) + 2, out g2);
                using (g2)
                {
                    if (kind == "E") g2.FillEllipse(B(c), fx, fy, w * RS, h * RS);
                    else using (GraphicsPath p = RoundPath(fx, fy, w * RS, h * RS, r * RS)) g2.FillPath(B(c), p);
                }
                sp = new Sprite { Bmp = b };
                Put(key, sp);
            }
            sp.Last = frame;
            BlitDev(g, sp.Bmp, ix, iy);
            return true;
        }

        /// <summary>Desenho fixo do tamanho do widget, feito uma vez e só copiado depois (ex.: traçado do mapa).</summary>
        public static void Cached(Graphics g, string key, float w, float h, Action<Graphics> draw)
        {
            if (!UseCache) { draw(g); return; }
            Static(g, "C|" + key + "|" + RS.ToString(CI), w, h, draw);
        }
        /// <summary>Elipse preenchida (LEDs, indicadores).</summary>
        public static void Ellipse(Graphics g, Color c, float x, float y, float w, float h)
        {
            if (w <= 0.5f || h <= 0.5f) return;
            if (UseCache && ShapeCached(g, "E", c, x, y, w, h, 0, true)) return;
            g.FillEllipse(B(c), x, y, w, h);
        }

        /// <summary>Sprite de tamanho fixo desenhado uma vez (fundo de painel, faixa de título).</summary>
        static void Static(Graphics g, string key, float w, float h, Action<Graphics> draw)
        {
            Sprite sp;
            if (!sprites.TryGetValue(key, out sp))
            {
                Graphics g2;
                Bitmap b = NewSprite((int)Math.Ceiling(w * RS) + 1, (int)Math.Ceiling(h * RS) + 1, out g2);
                using (g2) { g2.ScaleTransform(RS, RS); draw(g2); }
                sp = new Sprite { Bmp = b };
                Put(key, sp);
            }
            sp.Last = frame;
            BlitDev(g, sp.Bmp, 0, (int)Math.Round(OY * RS));
        }

        // ------------------------------------------------------------ tipografia
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        // Por referência: Font.Equals compara por valor, e M(14.5) (número) seria igual a S(14.5) (texto). Com a comparação por
        // valor, o texto comum do mesmo tamanho de uma fonte de número saía letra por letra (bug do "Treino · Tarumã", v2.4).
        static readonly HashSet<Font> numeric = new HashSet<Font>(SameFont.I);
        static readonly bool HasDin = FontExists("Bahnschrift");
        public static string Mono = HasDin ? "Bahnschrift" : "Consolas";
        public static string Sans = HasDin ? "Bahnschrift" : "Segoe UI";
        static readonly string SansBold = HasDin ? "Bahnschrift SemiBold" : "Segoe UI Semibold";
        static readonly string Narrow = HasDin ? "Bahnschrift SemiCondensed" : "Segoe UI";
        static readonly string NarrowBold = HasDin ? "Bahnschrift SemiBold SemiConden" : "Segoe UI Semibold";

        static bool FontExists(string name)
        {
            try { using (Font f = new Font(name, 10f)) return f.Name == name; } catch { return false; }
        }

        public static Font F(string family, float size, FontStyle st)
        {
            string k = family + size + st;
            Font f;
            if (!fonts.TryGetValue(k, out f)) { f = new Font(family, size, st, GraphicsUnit.Pixel); fonts[k] = f; }
            return f;
        }
        static Font Num(string family, float size)
        {
            string k = "#" + family + size;
            Font f;
            if (!fonts.TryGetValue(k, out f))
            {
                f = new Font(family, size, FontStyle.Regular, GraphicsUnit.Pixel); fonts[k] = f; numeric.Add(f);
                textTwin[f] = F(family, size, FontStyle.Regular);
            }
            return f;
        }

        /// <summary>Fonte de texto com a mesma família e tamanho de cada fonte de números.</summary>
        static readonly Dictionary<Font, Font> textTwin = new Dictionary<Font, Font>(SameFont.I);

        /// <summary>
        /// Palavra numa fonte de números ("LÍDER", "+1 VOLTA") vai para a fonte de texto do mesmo tamanho: letra por letra em
        /// largura fixa fica com o espaçamento torto. Valor com unidade ("27.8 psi") continua em números, para não tremer.
        /// </summary>
        static Font Effective(string s, Font f)
        {
            Font twin;
            if (!textTwin.TryGetValue(f, out twin)) return f;
            int letters = 0; bool digit = false;
            foreach (char ch in s) { if (char.IsLetter(ch)) letters++; else if (ch >= '0' && ch <= '9') digit = true; }
            return (letters >= 4 || (!digit && letters > 0)) ? twin : f;
        }
        /// <summary>Menor letra usada (px na escala 1): rótulos de 10–11 px ficavam ilegíveis em jogo.</summary>
        public const float MinText = 12f;
        static float Sz(float size) { return Math.Max(MinText, size); }
        /// <summary>Números (largura fixa por dígito, não "tremem" ao mudar).</summary>
        public static Font M(float size) { return Num(Sans, Sz(size)); }
        public static Font MB(float size) { return Num(SansBold, Sz(size)); }
        /// <summary>Rótulos e textos.</summary>
        public static Font S(float size) { return F(Sans, Sz(size), FontStyle.Regular); }
        public static Font SB(float size) { return F(SansBold, Sz(size), FontStyle.Regular); }
        /// <summary>Nomes de pilotos (semicondensada: cabe mais). Abaixo de 14 px usa o peso médio, mais legível.</summary>
        public static Font N(float size) { return size < 14 ? F(NarrowBold, Sz(size), FontStyle.Regular) : F(Narrow, Sz(size), FontStyle.Regular); }
        public static Font NB(float size) { return F(NarrowBold, Sz(size), FontStyle.Regular); }

        static readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();
        public static Brush B(Color c)
        {
            SolidBrush b;
            int k = c.ToArgb();
            if (!brushes.TryGetValue(k, out b)) { b = new SolidBrush(c); brushes[k] = b; }
            return b;
        }

        static readonly StringFormat[] formats = new StringFormat[3];
        static StringFormat Fmt(int align)
        {
            if (formats[align + 1] == null)
            {
                StringFormat f = new StringFormat(StringFormat.GenericTypographic);
                f.Alignment = align < 0 ? StringAlignment.Near : (align == 0 ? StringAlignment.Center : StringAlignment.Far);
                f.LineAlignment = StringAlignment.Center;
                f.Trimming = StringTrimming.EllipsisCharacter;
                f.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces;
                formats[align + 1] = f;
            }
            return formats[align + 1];
        }

        static readonly Dictionary<Font, float[]> adv = new Dictionary<Font, float[]>(SameFont.I);
        static readonly Dictionary<long, float> charW = new Dictionary<long, float>();
        static Graphics measureG;

        static float CharWidth(Font f, char ch)
        {
            long k = ((long)f.GetHashCode() << 16) | ch;
            float w;
            if (charW.TryGetValue(k, out w)) return w;
            if (measureG == null) { measureG = Graphics.FromImage(new Bitmap(4, 4)); measureG.TextRenderingHint = Hint; }
            w = measureG.MeasureString(ch.ToString(), f, 1000, StringFormat.GenericTypographic).Width;
            if (ch == ' ') w = f.Size * 0.28f;
            charW[k] = w;
            return w;
        }

        /// <summary>Largura de cada caractere no modo tabular: dígitos com a largura do "0"; pontuação estreita.</summary>
        static float Advance(Font f, char ch)
        {
            float[] a;
            if (!adv.TryGetValue(f, out a)) { a = new float[] { CharWidth(f, '0'), CharWidth(f, '.') }; adv[f] = a; }
            if (ch >= '0' && ch <= '9') return a[0];
            if (ch == '.' || ch == ',' || ch == ':') return Math.Max(a[1], a[0] * 0.42f);
            return CharWidth(f, ch);
        }

        public static float Measure(string s, Font f)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            f = Effective(s, f);
            if (!numeric.Contains(f)) return TextWidth(s, f);
            float w = 0;
            foreach (char ch in s) w += Advance(f, ch);
            return w;
        }

        /// <summary>Texto alinhado (align: -1 esquerda, 0 centro, 1 direita) centralizado verticalmente.</summary>
        public static void Txt(Graphics g, string s, Font f, Color c, float x, float y, float w, float h, int align)
        {
            if (string.IsNullOrEmpty(s)) return;
            f = Effective(s, f);
            if (Audit != null) AuditText(g, s, f, x, y, w, h, align);
            if (UseCache) { TxtCached(g, s, f, c, x, y, w, h, align); return; }
            TxtDirect(g, s, f, c, x, y, w, h, align);
        }

        static void TxtDirect(Graphics g, string s, Font f, Color c, float x, float y, float w, float h, int align)
        {
            if (!numeric.Contains(f)) { g.DrawString(s, f, B(c), new RectangleF(x, y, w, h), Fmt(align)); return; }
            float tw = Measure(s, f);
            if (tw > w + 0.5f) { g.DrawString(s, f, B(c), new RectangleF(x, y, w, h), Fmt(align)); return; } // não cabe: deixa o GDI+ cortar
            float cx = align < 0 ? x : (align == 0 ? x + (w - tw) / 2 : x + w - tw);
            Brush br = B(c);
            StringFormat sf = Fmt(0);
            foreach (char ch in s)
            {
                float a = Advance(f, ch);
                if (ch != ' ') g.DrawString(ch.ToString(), f, br, new RectangleF(cx - 4, y, a + 8, h), sf);
                cx += a;
            }
        }

        /// <summary>Rótulo pequeno em maiúsculas (cabeçalhos de coluna, títulos de bloco).</summary>
        public static void Caption(Graphics g, string s, Color c, float x, float y, float w, float h, int align)
        {
            Txt(g, (s ?? "").ToUpperInvariant(), SB(10.5f), c, x, y, w, h, align);
        }

        // ------------------------------------------------------------ formas
        public static void Fill(Graphics g, Color c, float x, float y, float w, float h)
        {
            if (w <= 0 || h <= 0) return;
            g.FillRectangle(B(c), x, y, w, h);
        }

        public static GraphicsPath RoundPath(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            r = Math.Min(r, Math.Min(w, h) / 2);
            float d = r * 2;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Round(Graphics g, Color c, float x, float y, float w, float h, float r)
        {
            if (w <= 0.5f || h <= 0.5f) return;
            if (r <= 0.5f) { Fill(g, c, x, y, w, h); return; }
            if (UseCache && w * RS <= 600 && h * RS <= 300 && ShapeCached(g, "R", c, x, y, w, h, r, false)) return;
            using (GraphicsPath p = RoundPath(x, y, w, h, r)) g.FillPath(B(c), p);
        }

        /// <summary>Fundo padrão de widget: contorno escuro, leve degradê e brilho interno no topo.</summary>
        public static void Panel(Graphics g, float w, float h)
        {
            if (UseCache) { Static(g, "P|" + w.ToString(CI) + "|" + h.ToString(CI) + "|" + RS.ToString(CI), w, h, g2 => PanelDirect(g2, w, h)); return; }
            PanelDirect(g, w, h);
        }

        static void PanelDirect(Graphics g, float w, float h)
        {
            // visual 2.0: vidro escuro liso, cantos de 10 px e um fio claro por dentro (sem degradê nem contorno preto)
            const float r = 10;
            using (GraphicsPath outer = RoundPath(0, 0, w, h, r)) g.FillPath(B(Glass), outer);
            using (GraphicsPath inner = RoundPath(0.5f, 0.5f, w - 1, h - 1, r - 0.5f))
            using (Pen p = new Pen(Color.FromArgb(18, 255, 255, 255), 1f)) g.DrawPath(p, inner);
        }
        /// <summary>Faixa de título do widget (18 px): marca de cor, título e texto à direita.</summary>
        public const float HeadH = 22;
        public static void Header(Graphics g, float w, string title, string right, Color mark)
        {
            if (UseCache) Static(g, "H|" + w.ToString(CI) + "|" + mark.ToArgb().ToString(CI) + "|" + RS.ToString(CI), w, HeadH, g2 => HeaderBg(g2, w, mark));
            else HeaderBg(g, w, mark);
            Caption(g, title, Text, 16, 0, w * 0.6f, HeadH, -1);
            if (!string.IsNullOrEmpty(right)) Txt(g, right, M(13), Dim, w * 0.4f, 0, w * 0.6f - 9, HeadH, 1);
        }

        static void HeaderBg(Graphics g, float w, Color mark)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                const float r = 6;
                p.AddArc(0, 0, r * 2, r * 2, 180, 90);
                p.AddArc(w - r * 2, 0, r * 2, r * 2, 270, 90);
                p.AddLine(w, HeadH, 0, HeadH);
                p.CloseFigure();
                g.FillPath(B(BgHead), p);
            }
            using (GraphicsPath p = RoundPath(8, 6, 3, HeadH - 12, 1.5f)) g.FillPath(B(mark), p);
            Fill(g, Color.FromArgb(40, 255, 255, 255), 0, HeadH - 1, w, 1);
        }

        /// <summary>Etiqueta arredondada (BOX, DRS, +1 V...).</summary>
        public static void Chip(Graphics g, string s, Color bg, Color fg, float x, float y, float w, float h)
        {
            Round(g, bg, x, y, w, h, Math.Min(4, h / 2));
            Txt(g, s, SB(Math.Max(9, h * 0.66f)), fg, x, y, w, h + 1, 0);
        }

        /// <summary>Barra horizontal com fundo, preenchimento arredondado e brilho no topo.</summary>
        public static void Bar(Graphics g, float x, float y, float w, float h, float frac, Color col)
        {
            frac = Math.Max(0, Math.Min(1, frac));
            Round(g, Track, x, y, w, h, h / 2);
            if (frac <= 0.001f) return;
            float fw = Math.Max(h, w * frac);
            Round(g, col, x, y, fw, h, h / 2);
            if (h >= 6) Round(g, Color.FromArgb(55, 255, 255, 255), x + 1, y + 1, fw - 2, h * 0.38f, h * 0.2f);
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static Color WithAlpha(Color c, int a) { return Color.FromArgb(a, c.R, c.G, c.B); }

        /// <summary>Escala térmica: azul (frio) → verde (ideal) → amarelo → vermelho (quente).</summary>
        public static Color Heat(float t, float lo, float hi)
        {
            Color cold = Color.FromArgb(64, 128, 255), ok = Color.FromArgb(48, 196, 96), warm = Color.FromArgb(244, 196, 48), hot = Color.FromArgb(236, 56, 56);
            if (t <= 0) return Color.FromArgb(70, 74, 84);
            if (t < lo) return Lerp(cold, ok, 1 - (lo - t) / 25f);
            if (t <= hi) return ok;
            float over = t - hi;
            if (over < 10) return Lerp(ok, warm, over / 10f);
            return Lerp(warm, hot, (over - 10) / 15f);
        }

        /// <summary>Cor de texto legível sobre um fundo colorido.</summary>
        public static Color On(Color bg) { return (bg.R * 0.299 + bg.G * 0.587 + bg.B * 0.114) > 150 ? Color.FromArgb(12, 14, 18) : Text; }

        public static string LapTime(float s)
        {
            if (s <= 0 || float.IsNaN(s) || s > 36000) return "-:--.---";
            int m = (int)(s / 60);
            float r = s - m * 60;
            return m.ToString(CultureInfo.InvariantCulture) + ":" + r.ToString("00.000", CultureInfo.InvariantCulture);
        }

        public static string SecTime(float s)
        {
            if (s <= 0 || float.IsNaN(s)) return "--.---";
            if (s >= 60) return LapTime(s);
            return s.ToString("0.000", CultureInfo.InvariantCulture);
        }

        public static string Clock(double secs)
        {
            if (secs < 0) secs = 0;
            int h = (int)(secs / 3600), m = (int)(secs % 3600 / 60), s = (int)(secs % 60);
            return h > 0 ? string.Format("{0}:{1:00}:{2:00}", h, m, s) : string.Format("{0:00}:{1:00}", m, s);
        }

        // ------------------------------------------------------------ auditoria (só no --auditoria-teste)
        /// <summary>Quando não é nulo, cada texto desenhado é conferido e os problemas vão para esta lista.</summary>
        public static List<string> Audit;
        /// <summary>Widget em desenho e o tamanho dele em pixels reais (para achar texto fora da área).</summary>
        public static string AuditWho;
        public static SizeF AuditSize;
        static readonly HashSet<string> auditSeen = new HashSet<string>();

        static void AuditAdd(string s) { if (auditSeen.Add(s)) Audit.Add(s); }

        static void AuditText(Graphics g, string s, Font f, float x, float y, float w, float h, int align)
        {
            string who = AuditWho ?? "?";
            float tw = Measure(s, f);
            if (tw > w + 0.5f)
                AuditAdd(who + " | corta | \"" + s + "\" precisa de " + tw.ToString("0", CI) + " px e tem " + w.ToString("0", CI));
            if (numeric.Contains(f))
            {
                int letters = 0;
                foreach (char ch in s) if (char.IsLetter(ch)) letters++;
                if (letters >= 4) AuditAdd(who + " | letra por letra | \"" + s + "\" está numa fonte de números");
            }
            float vis = Math.Min(tw, w);
            float lx = align < 0 ? x : (align == 0 ? x + (w - vis) / 2 : x + w - vis);
            float cy = y + h / 2, half = f.Size * 0.62f;
            PointF[] p = { new PointF(lx, cy - half), new PointF(lx + vis, cy + half) };
            using (Matrix m = g.Transform) m.TransformPoints(p);
            if (p[0].X < -1.5f || p[0].Y < -1.5f || p[1].X > AuditSize.Width + 1.5f || p[1].Y > AuditSize.Height + 1.5f)
                AuditAdd(who + " | fora do widget | \"" + s + "\"");
        }

        /// <summary>Modo de suavização do texto (o teste --texto-teste compara as opções).</summary>
        public static TextRenderingHint Hint = TextRenderingHint.AntiAlias;

        /// <summary>Esvazia os caches de desenho (teste: comparar modos de texto lado a lado).</summary>
        public static void ClearCache()
        {
            foreach (Sprite s in sprites.Values) s.Bmp.Dispose();
            sprites.Clear(); seen.Clear(); widths.Clear(); charW.Clear(); adv.Clear(); measureG = null;
        }

        public static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = Hint;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.InterpolationMode = InterpolationMode.NearestNeighbor; // sprites são copiados 1:1
        }

        /// <summary>Cor estável a partir do nome da classe (para tarja de multiclasse).</summary>
        public static Color ClassColor(string cls)
        {
            Color[] pal = { Color.FromArgb(255, 180, 40), Color.FromArgb(70, 200, 255), Color.FromArgb(240, 80, 140), Color.FromArgb(120, 220, 90), Color.FromArgb(180, 120, 255), Color.FromArgb(255, 120, 60) };
            int h = 0;
            foreach (char ch in cls ?? "") h = h * 31 + ch;
            return pal[(h & 0x7fffffff) % pal.Length];
        }
    }

    /// <summary>Compara fontes pelo objeto (referência), não pelo valor: cada Font criada pelo Theme tem papel próprio.</summary>
    sealed class SameFont : IEqualityComparer<Font>
    {
        public static readonly SameFont I = new SameFont();
        public bool Equals(Font a, Font b) { return ReferenceEquals(a, b); }
        public int GetHashCode(Font f) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(f); }
    }
}
