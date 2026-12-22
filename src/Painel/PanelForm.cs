using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace AMS2Overlay
{
    /// <summary>Painel de controle: estado do jogo, widgets, posições na tela, atalhos e opções gerais.</summary>
    sealed partial class PanelForm : Form
    {
        // visual 2.0 (ver PanelUi.cs): fundo quase preto, cartões um tom acima, azul só no que está ligado ou selecionado
        static readonly Color Bg = Lz.Bg, Bg2 = Lz.Card, Bg3 = Lz.Chip;
        static readonly Color Fg = Lz.Fg, Dim = Lz.Dim, Acc = Lz.Acc;
        static readonly Color Ok = Color.FromArgb(53, 208, 127), Warn = Color.FromArgb(255, 200, 61), Bad = Color.FromArgb(255, 110, 110);
        // fontes já na escala do monitor (Lz.SetScale, no começo do construtor)
        static Font FBody { get { return Lz.Body; } }
        static Font FBold { get { return Lz.Bold; } }
        static Font FTitle { get { return Lz.Title; } }
        static Font FBig { get { return Lz.Big; } }
        /// <summary>Verdadeiro depois que o painel foi escalado: controles criados depois (opções do widget) precisam ser escalados ao criar.</summary>
        bool scaledUp;
        void ScaleNew(Control c) { if (scaledUp) c.Scale(new SizeF(Lz.K, Lz.K)); }

        readonly App app;
        readonly Config cfg;
        readonly Panel body;
        readonly Dictionary<string, Panel> pages = new Dictionary<string, Panel>();
        readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
        readonly Timer refresh = new Timer { Interval = 500 };
        bool loading;
        internal bool AllowClose;
        bool wasMinimized;

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        const int SW_SHOWMINNOACTIVE = 7;

        bool InTaskbar { get { return cfg.GetB("geral", "barra_de_tarefas", true); } }

        /// <summary>Coloca o painel minimizado na barra de tarefas sem tirar o foco de quem está na frente (o jogo).</summary>
        bool quietShow;
        protected override bool ShowWithoutActivation { get { return quietShow || base.ShowWithoutActivation; } }

        internal void ShowMinimizedQuiet()
        {
            // Antes a janela era só minimizada pelo Windows e o WinForms nunca a "mostrava": os botões e textos não eram
            // criados, e ao clicar no ícone da barra de tarefas o painel abria todo preto. Agora mostra de verdade,
            // invisível e sem tirar o foco do jogo, e só então minimiza.
            quietShow = true;
            try
            {
                Opacity = 0;
                if (!Visible) Show();
                wasMinimized = true;
                ShowWindow(Handle, SW_SHOWMINNOACTIVE);
            }
            finally
            {
                Opacity = 1;
                quietShow = false;
            }
        }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

        /// <summary>Teste: mostra o painel escondido pelo DWM (desenhado de verdade, mas nunca na tela) e sem tirar o foco.</summary>
        internal void TestShow()
        {
            ShowInTaskbar = false;
            int one = 1;
            DwmSetWindowAttribute(Handle, 13, ref one, 4);
            quietShow = true;
            try { Show(); } finally { quietShow = false; }
        }

        /// <summary>Teste: abre uma página (e, na de widgets, seleciona um deles).</summary>
        internal void TestPage(string key, int widget)
        {
            ShowPage(key);
            if (widget >= 0) list.SelectedIndex = widget;
            RefreshLive();
        }

        bool OnScreen { get { return IsHandleCreated && IsWindowVisible(Handle) && WindowState != FormWindowState.Minimized; } }

        public PanelForm(App app)
        {
            this.app = app; cfg = app.cfg;
            // tudo é montado em medidas lógicas de Full HD (980 x 640) e escalado no fim pelo tamanho do monitor
            Lz.SetScale(Lz.ScaleFor(Screen.PrimaryScreen));
            Text = "AMS2 Overlay " + Program.VersionLabel;
            using (Bitmap b = Program.Logo(32)) Icon = Icon.FromHandle(b.GetHicon());
            ClientSize = new Size(980, 640);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg; ForeColor = Fg; Font = FBody;

            Panel nav = new Panel { Dock = DockStyle.Left, Width = 190, BackColor = Lz.Side };
            body = new Panel { Dock = DockStyle.Fill, BackColor = Bg, Padding = new Padding(0) };
            Controls.Add(body);
            Controls.Add(nav);

            PictureBox logo = new PictureBox { Image = Program.Logo(Lz.S(34)), Location = new Point(16, 18), Size = new Size(34, 34), SizeMode = PictureBoxSizeMode.Zoom };
            nav.Controls.Add(logo);
            nav.Controls.Add(new Label { Text = "AMS2 Overlay", Font = FBold, ForeColor = Fg, Location = new Point(56, 17), AutoSize = true });
            nav.Controls.Add(new Label { Text = "versão " + Program.Version, Font = Lz.Small, ForeColor = Lz.Faint, Location = new Point(57, 35), AutoSize = true });
            if (Program.Teste) // canal de teste (v4.1): etiqueta laranja ao lado da versão
                nav.Controls.Add(new Label { Text = "TESTE", Font = FBold, ForeColor = Color.FromArgb(4, 18, 29), BackColor = Color.FromArgb(255, 140, 40), Location = new Point(126, 34), AutoSize = true, Padding = new Padding(4, 0, 4, 0) });

            string[][] items = { new[] { "inicio", "Início" }, new[] { "widgets", "Widgets" }, new[] { "layout", "Layout na tela" }, new[] { "atalhos", "Teclas de atalho" }, new[] { "transmissao", "Transmissão" }, new[] { "geral", "Geral" } };
            int y = 76;
            foreach (string[] it in items)
            {
                string key = it[0];
                NavItem b = NavButton(it[1], key, y);
                b.Click += (s, e) => ShowPage(key);
                nav.Controls.Add(b);
                navButtons[key] = b;
                y += 38;
            }
            // estado do overlay, sempre à vista
            RoundPanel st = new RoundPanel { Location = new Point(10, 640 - 118), Size = new Size(170, 56), BackColor = Lz.Side, Fill = Lz.Card, Border = Color.Transparent, Radius = 8 };
            navDot = new StatusDot { Location = new Point(10, 10), Size = new Size(14, 14), Color = Ok };
            navState = new Label { Text = "Rodando", Font = FBold, ForeColor = Fg, Location = new Point(28, 7), AutoSize = true, BackColor = Color.Transparent };
            navCost = new Label { Text = "", Font = Lz.Small, ForeColor = Dim, Location = new Point(10, 30), AutoSize = true, BackColor = Color.Transparent };
            st.Controls.Add(navDot); st.Controls.Add(navState); st.Controls.Add(navCost);
            nav.Controls.Add(st);
            NavItem quit = NavButton("Sair do overlay", "sair", 640 - 52);
            quit.Danger = true;
            quit.Click += (s, e) => { if (AskQuit()) app.Quit(); };
            nav.Controls.Add(quit);

            pages["inicio"] = BuildHome();
            pages["widgets"] = BuildWidgets();
            pages["layout"] = BuildLayout();
            pages["atalhos"] = BuildHotkeys();
            pages["transmissao"] = BuildBroadcast();
            pages["geral"] = BuildGeneral();
            foreach (Panel p in pages.Values) { p.Visible = false; body.Controls.Add(p); }
            ShowPage("inicio");

            // escala pelo monitor: posições e tamanhos (as fontes e os controles desenhados já vêm na escala)
            if (Lz.K != 1f) Scale(new SizeF(Lz.K, Lz.K));
            ClientSize = new Size(Lz.S(980), Lz.S(640));
            scaledUp = true;

            refresh.Tick += (s, e) => { if (OnScreen) RefreshLive(); };
            previewTimer.Tick += (s, e) => UpdatePreview();
            refresh.Start();
        }

        /// <summary>A pergunta do "Sair do overlay" e do X da janela.</summary>
        bool AskQuit() { return Confirm("Fechar o AMS2 Overlay? Os widgets somem da tela."); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // v5.6: o X fecha o overlay, com a mesma pergunta do "Sair do overlay" (até a 5.5 ele só minimizava, e parecia defeito).
            // Para ficar só com os widgets, minimizar. O Quit fecha esta janela, por isso vai depois deste evento.
            if (!AllowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (AskQuit()) BeginInvoke((Action)app.Quit);
            }
            if (app.HotkeysSuspended) app.ApplyHotkeys();
            base.OnFormClosing(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) LoadAll();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            bool min = WindowState == FormWindowState.Minimized;
            if (wasMinimized && !min) LoadAll(); // voltou da barra de tarefas
            // sem o ícone na barra de tarefas, minimizar deixa só a bandeja (v5.6: antes era o X que fazia isso)
            if (min && !wasMinimized && !InTaskbar && IsHandleCreated) BeginInvoke((Action)Hide);
            wasMinimized = min;
        }

        // ------------------------------------------------------------ helpers
        StatusDot navDot;
        Label navState, navCost;

        static NavItem NavButton(string text, string icon, int y)
        {
            return new NavItem { Text = text, IconName = icon, Location = new Point(8, y), Size = new Size(174, 34) };
        }

        static Button Btn(string text, int x, int y, int w, bool primary)
        {
            return new PillButton { Text = text, Location = new Point(x, y), Size = new Size(w, 34), Primary = primary };
        }

        /// <summary>Rótulo pequeno em maiúsculas (título de seção).</summary>
        static Label CapLbl(string text, int x, int y)
        {
            return new Label { Text = text.ToUpperInvariant(), Location = new Point(x, y), AutoSize = true, ForeColor = Lz.Faint, Font = Lz.Cap, BackColor = Color.Transparent };
        }

        static Label Lbl(string text, int x, int y, Color c, Font f)
        {
            return new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = c, Font = f ?? FBody, BackColor = Color.Transparent };
        }

        static Label Wrap(string text, int x, int y, int w, int h, Color c)
        {
            return new Label { Text = text, Location = new Point(x, y), Size = new Size(w, h), ForeColor = c, Font = FBody, BackColor = Color.Transparent };
        }

        static Panel Page(string title, string subtitle)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Bg };
            p.Controls.Add(Lbl(title, 24, 16, Fg, FTitle));
            if (subtitle != null) { Label sl = Wrap(subtitle, 26, 50, 740, 40, Dim); sl.Font = Lz.Small; p.Controls.Add(sl); }
            return p;
        }

        static NumericUpDown Num(int x, int y, int w, decimal min, decimal max, int decimals, decimal step)
        {
            return new NumericUpDown { Location = new Point(x, y), Width = w, Minimum = min, Maximum = max, DecimalPlaces = decimals, Increment = step,
                                       BackColor = Bg3, ForeColor = Fg, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Right };
        }

        /// <summary>Opção de liga e desliga: uma chave com o texto ao lado.</summary>
        static CheckBox Chk(string text, int x, int y)
        {
            return new Toggle { Text = text, Location = new Point(x, y) };
        }

        /// <summary>Teste: o overlay.ini em uso pelo painel.</summary>
        internal Config TestConfig { get { return cfg; } }
        bool Confirm(string msg) { return MessageBox.Show(this, msg, "AMS2 Overlay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }

        void ShowPage(string key)
        {
            foreach (KeyValuePair<string, Panel> kv in pages) kv.Value.Visible = kv.Key == key;
            foreach (KeyValuePair<string, Button> kv in navButtons)
            {
                NavItem n = kv.Value as NavItem;
                if (n != null) { n.Selected = kv.Key == key; n.Invalidate(); }
            }
            if (key == "layout") canvas.Invalidate();
            if (key == "widgets") UpdatePreview();
            if (key == "transmissao" && bcTitle != null && !bcTitle.Focused) { loading = true; try { bcTitle.Text = cfg.Get("transmissao", "titulo", "Minha Liga"); } finally { loading = false; } }
        }

        void LoadAll()
        {
            loading = true;
            try { LoadGeneral(); LoadHotkeys(); LoadWidget(); RefreshLive(); }
            finally { loading = false; }
        }

        void Changed() { cfg.Save(); app.Refresh(); }
    }
}
