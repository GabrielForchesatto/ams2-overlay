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
        // ------------------------------------------------------------ TRANSMISSÃO
        Label bcStatus;
        CheckBox bcOn;
        TextBox bcTitle, bcColor;
        Panel bcSwatch;
        ComboBox bcGap;
        NumericUpDown bcBattle;
        Label bcBattleLbl;
        string bcBattleTrack;
        Button bcResult, bcMode;
        static readonly string[][] BcPages = {
            new[] { "Tudo (todos os widgets)", "tudo.html", "1920 x 1080" }, new[] { "Torre compacta", "torre.html", "320 x 900" },
            new[] { "Barra da sessão", "sessao.html", "1000 x 70" }, new[] { "Piloto em foco", "piloto.html", "1000 x 168" },
            new[] { "Batalha", "batalha.html", "420 x 140" }, new[] { "Volta melhor (treino/classif.)", "volta.html", "440 x 120" }, new[] { "Mapa da pista", "mapa.html", "360 x 360" },
            new[] { "Eventos", "eventos.html", "420 x 400" }, new[] { "Punições", "punicoes.html", "420 x 400" }, new[] { "Classificação completa", "resultado.html", "1200 x 1000" } };

        Panel BuildBroadcast()
        {
            // v2.4: dois blocos. "Na tela" é para quem assiste no PC (narrador, ou você acompanhando a corrida);
            // "No OBS" são os endereços que viram Fonte de navegador na live.
            Panel p = Page("Transmissão", "Gráficos de TV para quem assiste: na tela do PC (narrador, ou você acompanhando a corrida) ou no OBS, na live.");
            p.Controls.Add(CapLbl("Na tela", 26, 92));
            Panel c = Card(24, 114, 740, 136);
            bcMode = Btn("Mostrar na tela (modo TV)", 16, 14, 220, true);
            bcMode.Click += (s, e) => { app.SetMode(app.Mode == "transmissao" ? "piloto" : "transmissao"); RefreshLive(); };
            c.Controls.Add(bcMode);
            bcResult = Btn("Esconder classificação", 248, 14, 214, false);
            bcResult.Click += (s, e) => { if (app.bstate != null) app.bstate.ShowResults = !app.bstate.ShowResults; RefreshBroadcast(); };
            c.Controls.Add(bcResult);
            c.Controls.Add(Lbl("Nome da liga", 16, 64, Fg, null));
            bcTitle = new TextBox { Location = new Point(130, 60), Width = 220, BackColor = Bg3, ForeColor = Fg, BorderStyle = BorderStyle.FixedSingle };
            bcTitle.Leave += (s, e) => { if (loading) return; cfg.Set("transmissao", "titulo", bcTitle.Text.Trim()); cfg.Save(); };
            c.Controls.Add(bcTitle);
            c.Controls.Add(Lbl("Cor", 370, 64, Fg, null));
            bcColor = new TextBox { Location = new Point(404, 60), Width = 84, BackColor = Bg3, ForeColor = Fg, BorderStyle = BorderStyle.FixedSingle };
            bcColor.Leave += (s, e) => { if (loading) return; SetBcColor(bcColor.Text.Trim()); };
            c.Controls.Add(bcColor);
            bcSwatch = new Panel { Location = new Point(494, 60), Size = new Size(24, 23), Cursor = Cursors.Hand };
            bcSwatch.Click += (s, e) =>
            {
                using (ColorDialog dlg = new ColorDialog { FullOpen = true, Color = bcSwatch.BackColor })
                    if (dlg.ShowDialog(this) == DialogResult.OK) SetBcColor("#" + dlg.Color.R.ToString("x2") + dlg.Color.G.ToString("x2") + dlg.Color.B.ToString("x2"));
            };
            c.Controls.Add(bcSwatch);
            c.Controls.Add(Lbl("Gap (OBS)", 528, 100, Fg, null));
            bcGap = new ComboBox { Location = new Point(608, 96), Width = 116, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Bg3, ForeColor = Fg, FlatStyle = FlatStyle.Flat };
            bcGap.Items.AddRange(new object[] { "alternar", "intervalo", "lider" });
            bcGap.SelectedIndexChanged += (s, e) => { if (loading || bcGap.SelectedItem == null) return; cfg.Set("transmissao", "torre_gap", (string)bcGap.SelectedItem); cfg.Save(); };
            c.Controls.Add(bcGap);
            c.Controls.Add(Lbl("Batalha (s)", 16, 100, Fg, null));
            // a que pista o número vale (e o padrão das outras)
            bcBattleLbl = Lbl("", 214, 100, Dim, null); bcBattleLbl.AutoSize = false; bcBattleLbl.Size = new Size(300, 22); bcBattleLbl.AutoEllipsis = true;
            c.Controls.Add(bcBattleLbl);
            bcBattle = Num(130, 96, 70, 0.2m, 5, 1, 0.1m);
            // por pista (v2.8): com uma pista conhecida, o valor vale só para ela ([batalha_pistas]); sem pista, é o padrão geral
            bcBattle.ValueChanged += (s, e) =>
            {
                if (loading) return;
                string tk = app.bstate != null ? app.bstate.TrackKey : "";
                if (tk.Length > 0) cfg.Set("batalha_pistas", tk, (float)bcBattle.Value); else cfg.Set("transmissao", "batalha_segundos", (float)bcBattle.Value);
                cfg.Save();
            };
            c.Controls.Add(bcBattle);
            p.Controls.Add(c);

            p.Controls.Add(CapLbl("No OBS (para a live)", 26, 264));
            Panel o = Card(24, 286, 740, 66);
            bcStatus = Lbl("", 16, 10, Fg, FBold); o.Controls.Add(bcStatus);
            bcOn = Chk("Ligar o servidor (cada endereço abaixo vira uma Fonte de navegador)", 16, 36);
            bcOn.CheckedChanged += (s, e) => { if (loading) return; cfg.Set("transmissao", "ativo", bcOn.Checked); cfg.Save(); app.StartBroadcast(); RefreshBroadcast(); };
            o.Controls.Add(bcOn);
            Button open = Btn("Guia e prévia no navegador", 520, 16, 204, false);
            open.Click += (s, e) => { try { Process.Start(app.BroadcastUrl("index.html")); } catch { } };
            o.Controls.Add(open);
            p.Controls.Add(o);

            int y = 358;
            foreach (string[] it in BcPages)
            {
                string file = it[1];
                Panel row = Card(24, y, 740, 25); // v5.5: 10 páginas; linhas mais baixas para caber tudo
                row.Controls.Add(Lbl(it[0], 12, 3, Fg, null));
                Label url = Lbl("", 250, 3, Dim, null); url.Tag = file; row.Controls.Add(url);
                row.Controls.Add(Lbl(it[2], 540, 3, Faint(), null));
                Button copy = Btn("Copiar", 640, 2, 90, false); copy.Height = 21;
                copy.Click += (s, e) => { try { Clipboard.SetText(app.BroadcastUrl(file)); copy.Text = "Copiado"; } catch { } };
                row.Controls.Add(copy);
                p.Controls.Add(row);
                y += 27;
            }
            return p;
        }
        static Color Faint() { return Color.FromArgb(105, 113, 127); }

        /// <summary>Campo da batalha mostra o valor da pista atual; só recarrega quando a pista muda (não atrapalha a digitação).</summary>
        void SyncBattle()
        {
            if (bcBattle == null) return;
            string tk = app.bstate != null ? app.bstate.TrackKey : "";
            if (tk == bcBattleTrack) return;
            bcBattleTrack = tk;
            float def = cfg.GetF("transmissao", "batalha_segundos", 1.0f);
            string lbl = tk.Length > 0 ? "em " + (app.bstate.TrackLabel.Length > 0 ? app.bstate.TrackLabel : tk) + "  ·  outras: " + def.ToString("0.0", CultureInfo.InvariantCulture) + " s" : "padrão de todas as pistas";
            bcBattleLbl.Text = lbl;
            bool was = loading; loading = true;
            try { SetNum(bcBattle, (decimal)Math.Round(BroadcastState.BattleLimit(cfg, tk), 1)); }
            finally { loading = was; }
        }

        void SetBcColor(string hex)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(hex, "^#[0-9a-fA-F]{6}$")) { bcColor.Text = cfg.Get("transmissao", "cor", "#1ca6ff"); return; }
            cfg.Set("transmissao", "cor", hex.ToLowerInvariant()); cfg.Save();
            bcColor.Text = hex.ToLowerInvariant();
            bcSwatch.BackColor = ColorTranslator.FromHtml(hex);
        }

        void LoadBroadcast()
        {
            bcOn.Checked = cfg.GetB("transmissao", "ativo", true);
            bcTitle.Text = cfg.Get("transmissao", "titulo", "Minha Liga");
            string col = cfg.Get("transmissao", "cor", "#1ca6ff");
            bcColor.Text = col;
            try { bcSwatch.BackColor = ColorTranslator.FromHtml(col); } catch { }
            string gm = cfg.Get("transmissao", "torre_gap", "alternar");
            bcGap.SelectedItem = bcGap.Items.Contains(gm) ? gm : "alternar";
            bcBattleTrack = null; SyncBattle();
        }

        void RefreshBroadcast()
        {
            if (bcStatus == null) return;
            BroadcastServer srv = app.broadcast;
            if (srv == null || srv.AnalysisOnly) { bcStatus.Text = "Servidor desligado"; bcStatus.ForeColor = Dim; }
            else if (!srv.Running) { bcStatus.Text = "Erro: " + srv.Error; bcStatus.ForeColor = Bad; }
            else
            {
                int n = srv.Clients;
                bcStatus.Text = "No ar em http://localhost:" + srv.Port + "  ·  " + (n == 0 ? "nenhuma fonte conectada" : n + (n == 1 ? " fonte conectada" : " fontes conectadas"));
                bcStatus.ForeColor = n > 0 ? Ok : Fg;
            }
            SyncBattle();
            bool res = app.bstate != null && app.bstate.ShowResults;
            bcResult.Text = res ? "Esconder classificação" : "Mostrar classificação";
            if (!pages.ContainsKey("transmissao")) return;
            foreach (Control row in pages["transmissao"].Controls)
                foreach (Control ch in row.Controls)
                    if (ch is Label && ch.Tag is string) ch.Text = app.BroadcastUrl((string)ch.Tag).Replace("http://", "");
        }
    }
}
