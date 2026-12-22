using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace AMS2Overlay
{
    sealed partial class PanelForm
    {
        // ------------------------------------------------------------ WIDGETS
        WidgetList list;
        OverlayWindow selected;
        Label wTitle, wDesc, wPct;
        NumericUpDown numX, numY;
        Slider sldScale;
        ChipToggle[] sessChips;
        static readonly string[][] SessKeys = { new[] { App.SessTreino, "Treino" }, new[] { App.SessQuali, "Classificação" }, new[] { App.SessCorrida, "Corrida" } };
        WidgetPreview preview;
        Panel optBox;

        sealed class Opt
        {
            public string Key, Label, Kind; // int, float, bool, choice, text
            public string Def; public decimal Min, Max, Step; public int Dec; public string[] Choices;
            /// <summary>Seção do overlay.ini quando não é a do widget (ex.: o título da copa fica em [transmissao]).</summary>
            public string Sec;
        }

        static Opt I(string k, string l, int def, int min, int max) { return new Opt { Key = k, Label = l, Kind = "int", Def = def.ToString(CultureInfo.InvariantCulture), Min = min, Max = max, Step = 1 }; }
        /// <summary>Largura ou altura própria do widget, em % (também muda arrastando a borda direita ou a de baixo).</summary>
        static Opt Pct(string k, string l) { Opt o = I(k, l, 100, Painter.MinStretch, Painter.MaxStretch); o.Step = 5; return o; }
        static Opt F(string k, string l, float def, decimal min, decimal max, decimal step, int dec) { return new Opt { Key = k, Label = l, Kind = "float", Def = def.ToString("0.###", CultureInfo.InvariantCulture), Min = min, Max = max, Step = step, Dec = dec }; }
        static Opt B(string k, string l, bool def) { return new Opt { Key = k, Label = l, Kind = "bool", Def = def ? "1" : "0" }; }
        static Opt C(string k, string l, string def, params string[] ch) { return new Opt { Key = k, Label = l, Kind = "choice", Def = def, Choices = ch }; }
        static Opt T(string k, string l, string def) { return new Opt { Key = k, Label = l, Kind = "text", Def = def }; }

        static readonly Dictionary<string, Opt[]> Options = new Dictionary<string, Opt[]> {
            { "relativo", new[] { Pct("largura", "Largura (%)"), I("carros_cada_lado", "Carros de cada lado", 3, 1, 8) } },
            { "classificacao", new[] { Pct("largura", "Largura (%)"), B("compacta", "Compacta: pódio e quem está perto de você", true), I("linhas", "Linhas (com a compacta desligada)", 14, 5, 40), C("gap", "Gap mostrado", "lider", "lider", "intervalo"), B("punicoes", "Coluna com a punição de agora de cada piloto", true) } },
            { "pedais", new[] { Pct("largura", "Largura (%): histórico mais longo"), Pct("altura", "Altura (%)"), B("volante", "Mostrar a barra do volante", false), B("entrada_bruta", "Usar entrada bruta (sem filtro de ajudas)", false) } },
            { "painel", new[] { F("troca_marcha", "Luz de troca (fração do giro máximo)", 0.96f, 0.70m, 1.00m, 0.01m, 2), C("velocidade", "Velocidade", "kmh", "kmh", "mph"), B("inverter_balanco", "Inverter balanço de freio", false) } },
            { "pneus", new[] { C("pressao", "Unidade da pressão", "psi", "psi", "bar", "kpa"), B("tres_temperaturas", "Mostrar as três temperaturas (interna, meio, externa)", false), B("freios", "Mostrar a temperatura dos freios", false),
                               F("temp_ideal_min", "Temperatura ideal mínima (°C)", 75, 0, 200, 1, 0), F("temp_ideal_max", "Temperatura ideal máxima (°C)", 100, 0, 200, 1, 0) } },
            { "combustivel", new[] { F("margem_voltas", "Margem ao abastecer (voltas)", 0.5f, 0, 5, 0.1m, 1) } },
            { "punicoes", new[] { B("contadores", "Contadores da sessão (inválidas, advertências, cumpridas)", true), F("segundos_invalida", "Aviso de volta inválida (s)", 5, 1, 30, 1, 0) } },
            { "delta", new[] { F("faixa_segundos", "Faixa da barra de delta (s)", 2, 0.2m, 10, 0.1m, 1), B("ideal", "Mostrar o tempo ideal (soma dos melhores setores)", true) } },
            { "carro", new[] { F("agua_max", "Água: alerta acima de (°C)", 105, 60, 150, 1, 0), F("oleo_max", "Óleo: alerta acima de (°C)", 125, 60, 180, 1, 0) } },
            { "tv_torre", new[] { I("linhas_quadro", "Linhas (pilotos)", 18, 5, 24), C("colunas", "Colunas", "ultima", "ambas", "ultima", "melhor"), C("estilo", "Estilo", "jogo", "jogo", "tv"), F("altura_linha", "Altura da linha (px)", 24.6f, 18, 64, 0.1m, 1), B("cabecalho_tempos", "Títulos MELHOR e ÚLTIMA em cima", false), B("acompanhar_jogo", "Uma linha por carro, como a lista do jogo", true), B("cores", "Roxo e verde nos tempos (o jogo usa só branco)", false), B("destacar_camera", "Destacar o carro da câmera", false), B("quadro_completo", "Quadro completo (nome, carro, diferença)", false), C("nome_piloto", "Piloto aparece como (o atalho troca)", "sigla", "sigla", "nome"), B("posicoes", "Posições ganhas e perdidas desde a largada", true) } },
            { "tv_sessao", new[] { new Opt { Sec = "transmissao", Key = "titulo", Label = "Título da copa", Kind = "text", Def = "Minha Liga" },
                                   B("mostrar_bandeira", "Faixa colorida da bandeira", true), B("mostrar_titulo", "Mostrar o título", true),
                                   B("mostrar_sessao", "Mostrar a sessão", true), B("mostrar_pista", "Mostrar a pista", true),
                                   B("completa", "Mostrar também volta/tempo e clima", false) } },
            { "tv_piloto", new[] { B("auto", "Mostrar só por 10 s quando a câmera troca de carro", false), B("setores", "Setores e tempo da volta em cima do nome", true) } },
            { "paginas", new[] { C("pagina_inicial", "Página ao abrir (ultima = a que estava)", "ultima", "ultima", "relativo", "tempos", "pneus", "combustivel", "pista", "estrategia"),
                                 B("tempos_delta", "Tempos: mostrar diferenças (desligado: tempos dos setores)", true), I("meta_voltas", "Estratégia: meta de economia (voltas)", 1, 0, 5) } },
            { "tv_cronometragem", new[] { I("linhas", "Linhas (pilotos)", 24, 5, 30), B("cabecalho", "Título da copa e volta/tempo em cima", true), B("ultima", "Coluna Última volta", true),
                                          new Opt { Sec = "transmissao", Key = "torre_gap", Label = "Diferença na corrida", Kind = "choice", Def = "alternar", Choices = new[] { "alternar", "intervalo", "lider" } } } },
            { "tv_mapa", new[] { B("espelhar", "Espelhar o mapa (se o traçado aparecer invertido)", false) } },
            { "tv_eventos", new[] { I("segundos", "Tempo de cada aviso na tela (s)", 8, 2, 30) } },
        };

        static readonly Dictionary<string, string> Desc = new Dictionary<string, string> {
            { "relativo", "Carros à frente e atrás na pista, com o gap em segundos." },
            { "classificacao", "Posições, punições, gap, última volta e melhor volta de cada piloto." },
            { "pedais", "Traço do acelerador e do freio, com as barras ao lado." },
            { "painel", "Marcha, velocidade, giro, luz de troca, ABS, TC e balanço de freio." },
            { "pneus", "Um bloco por pneu: a cor é a temperatura, a barrinha é o desgaste." },
            { "combustivel", "Quantas voltas o combustível dá e quanto sobra ou falta para o fim." },
            { "delta", "Delta ao vivo contra a melhor volta, previsão, setores e tempo ideal." },
            { "punicoes", "Sua punição em destaque e o que fazer; aparece só quando há algo." },
            { "tv_punicoes", "Quem está punido, de todos os pilotos; some quando não há nada." },
            { "sessao", "Sessão, posição, volta ou tempo restante e relógio." },
            { "bandeira", "Aparece só quando há bandeira, FCY ou punição." },
            { "carro", "Aparece só com alerta: temperatura alta ou dano." },
            { "paginas", "Um painel com 6 páginas (relativo, tempos, pneus, combustível, pista, estratégia). Troque pelas teclas ou pelo d-pad em Teclas de atalho." },
            { "tv_torre", "Melhor e última volta por posição, para pôr ao lado da lista do jogo." },
            { "tv_sessao", "Liga, sessão e pista. O título vale também para a torre, o resultado e o OBS." },
            { "tv_piloto", "O carro que a câmera mostra, com tempos e quem está perto." },
            { "tv_batalha", "Aparece quando dois carros estão perto; o limite (s) é por pista, na aba Transmissão." },
            { "tv_mapa", "Traçado aprendido na primeira volta, com os carros." },
            { "tv_volta_melhor", "No treino e na classificação, avisa quem entra no setor 3 em volta melhor e até onde pode subir." },
            { "tv_cronometragem", "A torre do OBS na tela: diferença, última volta, posições ganhas e quem sobe ou desce." },
            { "tv_eventos", "Volta mais rápida, boxes, ultrapassagens, abandonos e bandeiras." },
        };

        Panel BuildWidgets()
        {
            Panel p = Page("Widgets", null);
            // lista por grupo, com uma chave por widget
            list = new WidgetList { Location = new Point(24, 62), Size = new Size(236, 562) };
            foreach (OverlayWindow w in app.wins)
                list.Add(w.P.Title.StartsWith("TV: ") ? w.P.Title.Substring(4) : w.P.Title, w.P.Group == "transmissao" ? "Transmissão" : "Pilotagem");
            list.ItemToggled += (i, on) => { if (loading) return; cfg.Set(app.wins[i].P.Key, "ativo", on); Changed(); };
            list.SelectedIndexChanged += (s, e) => { selected = list.SelectedIndex >= 0 ? app.wins[list.SelectedIndex] : null; loading = true; try { LoadWidget(); } finally { loading = false; } };
            p.Controls.Add(list);

            wTitle = Lbl("", 274, 18, Fg, FBig); p.Controls.Add(wTitle);
            wDesc = Wrap("", 275, 42, 490, 20, Dim); wDesc.Font = Lz.Small; p.Controls.Add(wDesc);
            preview = new WidgetPreview { Location = new Point(274, 68), Size = new Size(490, 220) };
            p.Controls.Add(preview);
            // v4.3: painel de páginas: um botão por aba troca a página da prévia (e a do widget)
            pgTabs = new Panel { Location = new Point(274, 258), Size = new Size(490, 32), BackColor = Bg, Visible = false };
            p.Controls.Add(pgTabs);
            pgTabs.BringToFront();

            Panel c = Card(274, 298, 490, 124);
            c.Controls.Add(Lbl("Tamanho", 16, 14, Dim, null));
            sldScale = new Slider { Location = new Point(134, 10), Size = new Size(286, 24) };
            wPct = Lbl("100%", 430, 13, Fg, FBold);
            sldScale.ValueChanged += (s, e) =>
            {
                wPct.Text = sldScale.Value + "%";
                if (loading || selected == null) return;
                cfg.Set(selected.P.Key, "escala", sldScale.Value / 100f); Changed(); UpdatePreview();
            };
            c.Controls.Add(sldScale); c.Controls.Add(wPct);

            c.Controls.Add(Lbl("Aparece em", 16, 52, Dim, null));
            sessChips = new ChipToggle[SessKeys.Length];
            int sx = 140;
            for (int k = 0; k < SessKeys.Length; k++)
            {
                string sk = SessKeys[k][0];
                ChipToggle ch = new ChipToggle { Text = SessKeys[k][1], Location = new Point(sx, 47) };
                ch.CheckedChanged += (s, e) => { if (loading || selected == null) return; cfg.Set(selected.P.Key, sk, ch.Checked); Changed(); };
                sessChips[k] = ch; c.Controls.Add(ch);
                sx += (int)Math.Ceiling(ch.GetPreferredSize(Size.Empty).Width / Lz.K) + 8; // largura já vem na escala; a posição é lógica (o painel escala depois)
            }

            c.Controls.Add(Lbl("Posição X / Y", 16, 90, Dim, null));
            numX = Num(140, 86, 76, -10000, 10000, 0, 10); c.Controls.Add(numX);
            numY = Num(222, 86, 76, -10000, 10000, 0, 10); c.Controls.Add(numY);
            EventHandler mv = (s, e) => { if (loading || selected == null) return; app.MoveWidget(selected, (int)numX.Value, (int)numY.Value, true); };
            numX.ValueChanged += mv; numY.ValueChanged += mv;
            Button bDef = Btn("Padrão", 308, 82, 78, false); bDef.Height = 30;
            bDef.Click += (s, e) => { if (selected == null) return; app.ResetPosition(selected, true); loading = true; try { LoadWidget(); } finally { loading = false; } };
            Button bCenter = Btn("Centralizar", 392, 82, 88, false); bCenter.Height = 30;
            bCenter.Click += (s, e) =>
            {
                if (selected == null) return;
                Rectangle scr = Screen.FromControl(selected).Bounds; Size sz = app.WidgetSize(selected);
                app.MoveWidget(selected, scr.Left + (scr.Width - sz.Width) / 2, scr.Top + (scr.Height - sz.Height) / 2, true);
                loading = true; try { LoadWidget(); } finally { loading = false; }
            };
            c.Controls.Add(bDef); c.Controls.Add(bCenter);
            p.Controls.Add(c);

            p.Controls.Add(CapLbl("Opções", 276, 434));
            Button bAll = Btn("Restaurar este widget", 574, 424, 190, false); bAll.Height = 24;
            bAll.Click += (s, e) =>
            {
                if (selected == null || !Confirm("Voltar \"" + selected.P.Title + "\" ao padrão (posição, tamanho e opções)?")) return;
                RestoreWidget(selected);
                loading = true; try { LoadWidget(); } finally { loading = false; }
            };
            p.Controls.Add(bAll);
            Panel oc = Card(274, 454, 490, 170);
            optBox = new Panel { Location = new Point(6, 6), Size = new Size(478, 158), BackColor = Lz.Card, AutoScroll = true };
            oc.Controls.Add(optBox);
            p.Controls.Add(oc);
            return p;
        }

        static void SetNum(NumericUpDown n, decimal v) { n.Value = Math.Max(n.Minimum, Math.Min(n.Maximum, v)); }

        /// <summary>
        /// Volta um widget ao padrão (v2.9): posição, tamanho (100%), largura e altura próprias e as opções da página. Mantém
        /// se está ligado e em quais sessões aparece. Opções guardadas em outra seção (ex.: o título da copa, que é da
        /// transmissão toda) não são mexidas.
        /// </summary>
        /// <summary>Teste (--painel-teste): restaura sem perguntar.</summary>
        internal void TestRestore(string key) { foreach (OverlayWindow w in app.wins) if (w.P.Key == key) RestoreWidget(w); }

        void RestoreWidget(OverlayWindow w)
        {
            string key = w.P.Key;
            cfg.Set(key, "escala", w.P.DefScale); // v4.3: tamanho, largura e altura do layout padrão
            cfg.Set(key, "largura", w.P.DefWidth);
            cfg.Set(key, "altura", w.P.DefHeight);
            Opt[] opts;
            if (Options.TryGetValue(key, out opts))
                foreach (Opt o in opts)
                    if ((o.Sec == null || o.Sec == key) && o.Key != "largura" && o.Key != "altura") cfg.Set(key, o.Key, o.Def); // largura/altura: do layout padrão, acima
            if (key == "paginas") cfg.Set("paginas", "lista", string.Join(",", MfdPainter.AllPages)); // v4.3: todas as abas
            app.ResetPosition(w, false);
            cfg.Save();
            Changed();
        }

        void LoadWidget()
        {
            for (int i = 0; i < app.wins.Count; i++) list.SetItemChecked(i, cfg.GetB(app.wins[i].P.Key, "ativo", app.wins[i].P.DefOn));
            if (selected == null && app.wins.Count > 0) { list.SelectedIndex = 0; return; }
            if (selected == null) return;
            string k = selected.P.Key;
            wTitle.Text = selected.P.Title;
            string d; wDesc.Text = Desc.TryGetValue(k, out d) ? d : "";
            sldScale.Value = (int)Math.Round(cfg.GetF(k, "escala", selected.P.DefScale) * 100);
            wPct.Text = sldScale.Value + "%";
            for (int i = 0; i < sessChips.Length; i++) sessChips[i].Checked = cfg.GetB(k, SessKeys[i][0], true);
            SetNum(numX, cfg.GetI(k, "x", selected.Left));
            SetNum(numY, cfg.GetI(k, "y", selected.ContentTop));
            BuildOptions(k);
            BuildPageTabs(k);
            UpdatePreview();
        }

        /// <summary>Prévia do widget selecionado, com a corrida de exemplo própria do painel (não depende do jogo).</summary>
        PreviewSample sample;
        readonly Timer previewTimer = new Timer { Interval = 150 };
        readonly System.Diagnostics.Stopwatch previewClock = System.Diagnostics.Stopwatch.StartNew();
        double previewLast;

        void UpdatePreview()
        {
            if (preview == null || !OnScreen || !pages.ContainsKey("widgets") || !pages["widgets"].Visible) { previewTimer.Stop(); return; }
            if (!previewTimer.Enabled) { previewTimer.Start(); previewLast = previewClock.Elapsed.TotalSeconds; }
            if (selected == null) return;
            try
            {
                if (sample == null) sample = new PreviewSample(cfg, app.baseDir, app.StageTrack());
                double now = previewClock.Elapsed.TotalSeconds, dt = Math.Min(0.5, now - previewLast);
                previewLast = now;
                sample.Advance(sample.Ready ? dt : 131); // 1ª vez: 131 s de corrida de exemplo (cerca de 0,15 s de processamento)
                Bitmap b = sample.Draw(selected.P.Key, Lz.K); // na escala do painel: nítido em QHD e 4K
                preview.Note = b == null ? "Sem prévia para este widget." : "";
                preview.SetImage(b);
            }
            catch (Exception ex) { preview.Note = "Sem prévia agora (" + ex.GetType().Name + ")."; preview.SetImage(null); }
        }
        // ---- painel de páginas (v4.3): botões que trocam a prévia e chaves de quais abas o widget tem
        Panel pgTabs;
        static readonly string[] PageNames = { "Relativo", "Tempos", "Pneus", "Combustível", "Pista", "Estratégia" };

        List<string> PageList()
        {
            List<string> on = new List<string>();
            foreach (string s in cfg.Get("paginas", "lista", string.Join(",", MfdPainter.AllPages)).Split(','))
            {
                string k = s.Trim().ToLowerInvariant();
                if (Array.IndexOf(MfdPainter.AllPages, k) >= 0 && !on.Contains(k)) on.Add(k);
            }
            if (on.Count == 0) on.AddRange(MfdPainter.AllPages);
            return on;
        }

        void BuildPageTabs(string key)
        {
            bool show = key == "paginas";
            preview.Height = (int)Math.Round((show ? 186 : 220) * (scaledUp ? Lz.K : 1f));
            pgTabs.Visible = show;
            foreach (Control c in pgTabs.Controls) c.Dispose();
            pgTabs.Controls.Clear();
            if (!show) return;
            List<string> on = PageList();
            string cur = cfg.Get("paginas", "pagina", on[0]);
            if (!on.Contains(cur)) cur = on[0];
            // botões de largura igual, um por aba ligada; o da página atual fica azul
            int n = on.Count, gap = 4, bw = (490 - gap * (n - 1)) / n, x = 0;
            for (int i = 0; i < MfdPainter.AllPages.Length; i++)
            {
                string pk = MfdPainter.AllPages[i];
                if (!on.Contains(pk)) continue;
                Font tf = new Font(Lz.Small.FontFamily, Lz.Small.Size * 0.92f, Lz.Small.Style);
                string label = PageNames[i];
                if (TextRenderer.MeasureText(label, tf).Width > (bw - 14) * (scaledUp ? Lz.K : 1f) && pk == "combustivel") label = "Combust.";
                PillButton b = new PillButton { Text = label, Location = new Point(x, 1), Size = new Size(bw, 30), Primary = pk == cur, Font = tf, Tag = pk };
                b.Click += (s, e) =>
                {
                    cfg.Set("paginas", "pagina", pk); Changed();
                    foreach (Control o in pgTabs.Controls) { PillButton ob = o as PillButton; if (ob != null) { ob.Primary = ob == b; ob.Invalidate(); } }
                    UpdatePreview();
                };
                pgTabs.Controls.Add(b);
                x += bw + gap;
            }
            if (scaledUp) foreach (Control c in pgTabs.Controls) c.Scale(new SizeF(Lz.K, Lz.K));
        }

        /// <summary>Teste (--painel-teste): clica no botão de uma aba como o usuário faria.</summary>
        internal bool TestClickPageTab(string pk)
        {
            foreach (Control c in pgTabs.Controls) { PillButton b = c as PillButton; if (b != null && (string)b.Tag == pk) { b.PerformClick(); return true; } }
            return false;
        }

        /// <summary>Uma chave por aba, em 3 colunas. Pelo menos uma fica ligada. Devolve o y seguinte.</summary>
        int BuildPageSwitches(int y)
        {
            optBox.Controls.Add(Lbl("Abas do painel", 10, y + 2, Dim, FBold));
            y += 28;
            List<string> on = PageList();
            for (int i = 0; i < MfdPainter.AllPages.Length; i++)
            {
                string pk = MfdPainter.AllPages[i];
                CheckBox cb = Chk(PageNames[i], 10 + (i % 3) * 150, y + (i / 3) * 30);
                cb.Checked = on.Contains(pk);
                cb.CheckedChanged += (s, e) =>
                {
                    if (loading) return;
                    List<string> cur = PageList();
                    if (cb.Checked) { if (!cur.Contains(pk)) cur.Add(pk); }
                    else if (cur.Count > 1) cur.Remove(pk);
                    else { loading = true; try { cb.Checked = true; } finally { loading = false; } return; } // a última aba não sai
                    List<string> ordered = new List<string>();
                    foreach (string a in MfdPainter.AllPages) if (cur.Contains(a)) ordered.Add(a); // ordem fixa
                    cfg.Set("paginas", "lista", string.Join(",", ordered.ToArray())); Changed();
                    BuildPageTabs("paginas"); UpdatePreview();
                };
                optBox.Controls.Add(cb);
            }
            return y + 66;
        }

        void BuildOptions(string key)
        {
            optBox.SuspendLayout();
            foreach (Control c in optBox.Controls) c.Dispose();
            optBox.Controls.Clear();
            Opt[] opts;
            if (!Options.TryGetValue(key, out opts) || opts.Length == 0)
            {
                optBox.Controls.Add(Wrap("Este widget não tem outras opções.", 10, 8, 440, 22, Dim));
                optBox.ResumeLayout();
                return;
            }
            int y = 6;
            if (key == "paginas") y = BuildPageSwitches(y);
            foreach (Opt o in opts)
            {
                Opt opt = o;
                string sec = o.Sec ?? key; // seção do overlay.ini (normalmente a do widget)
                string def = o.Def;
                if (selected != null && (o.Key == "largura" || o.Key == "altura")) // v4.3: padrão do layout padrão do widget
                    def = (o.Key == "largura" ? selected.P.DefWidth : selected.P.DefHeight).ToString(CultureInfo.InvariantCulture);
                string cur = cfg.Get(sec, o.Key, def);
                if (o.Kind == "bool")
                {
                    CheckBox cb = Chk(o.Label, 10, y + 2);
                    cb.Checked = cur == "1" || cur.Equals("true", StringComparison.OrdinalIgnoreCase);
                    cb.CheckedChanged += (s, e) => { if (loading) return; cfg.Set(sec, opt.Key, cb.Checked); Changed(); UpdatePreview(); };
                    optBox.Controls.Add(cb);
                }
                else
                {
                    optBox.Controls.Add(Lbl(o.Label, 10, y + 4, Fg, null));
                    if (o.Kind == "choice")
                    {
                        ComboBox cmb = new ComboBox { Location = new Point(300, y), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Bg3, ForeColor = Fg, FlatStyle = FlatStyle.Flat };
                        cmb.Items.AddRange(o.Choices);
                        cmb.SelectedItem = Array.IndexOf(o.Choices, cur) >= 0 ? cur : o.Def;
                        cmb.SelectedIndexChanged += (s, e) => { if (loading) return; cfg.Set(sec, opt.Key, (string)cmb.SelectedItem); Changed(); UpdatePreview(); };
                        optBox.Controls.Add(cmb);
                    }
                    else if (o.Kind == "text")
                    {
                        TextBox tb = new TextBox { Location = new Point(220, y), Width = 230, Text = cur, BackColor = Bg3, ForeColor = Fg, BorderStyle = BorderStyle.FixedSingle };
                        // a prévia acompanha a digitação; o arquivo é gravado ao sair do campo
                        tb.TextChanged += (s, e) => { if (loading) return; cfg.Set(sec, opt.Key, tb.Text.Trim()); UpdatePreview(); };
                        tb.Leave += (s, e) => { if (loading) return; cfg.Set(sec, opt.Key, tb.Text.Trim()); Changed(); };
                        optBox.Controls.Add(tb);
                    }
                    else
                    {
                        NumericUpDown n = Num(360, y, 90, o.Min, o.Max, o.Dec, o.Step);
                        decimal v;
                        SetNum(n, decimal.TryParse(cur.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : decimal.Parse(o.Def, CultureInfo.InvariantCulture));
                        n.ValueChanged += (s, e) =>
                        {
                            if (loading) return;
                            if (opt.Kind == "int") cfg.Set(sec, opt.Key, (int)n.Value); else cfg.Set(sec, opt.Key, (float)n.Value);
                            Changed(); UpdatePreview();
                        };
                        optBox.Controls.Add(n);
                    }
                }
                y += 32;
            }
            if (scaledUp) foreach (Control c in optBox.Controls) c.Scale(new SizeF(Lz.K, Lz.K)); // criados depois da escala do painel
            optBox.ResumeLayout();
        }
    }
}
