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
        // ------------------------------------------------------------ INÍCIO
        Label gameStatus, gameHint, ovCost;
        StatusDot gameDot;
        OptionCard oPilot, oTv;
        CheckBox tShow, tLock;
        KeyChip kShow, kLock, kRestore;
        bool syncing; // as chaves estão sendo acertadas pelo estado do overlay (não é clique do usuário)

        Panel BuildHome()
        {
            Panel p = Page("Início", null);

            // jogo: conectado ou não, e em qual pista
            Panel hero = Card(24, 66, 740, 78);
            gameDot = new StatusDot { Location = new Point(16, 18), Size = new Size(42, 42) };
            hero.Controls.Add(gameDot);
            gameStatus = Lbl("", 70, 10, Fg, FBig); hero.Controls.Add(gameStatus);
            gameHint = Wrap("", 71, 37, 515, 40, Dim); gameHint.Font = Lz.Small; hero.Controls.Add(gameHint);
            Button bGame = Btn("Abrir o AMS2", 596, 22, 128, false);
            bGame.Click += (s, e) => app.LaunchGame();
            hero.Controls.Add(bGame);
            p.Controls.Add(hero);

            // modo: duas opções lado a lado
            p.Controls.Add(CapLbl("Modo", 26, 158));
            oPilot = new OptionCard { Title = "Piloto", Sub = "Widgets de pilotagem", Location = new Point(24, 180), Size = new Size(366, 60) };
            oTv = new OptionCard { Title = "Transmissão", Sub = "Gráficos de TV na tela", Location = new Point(398, 180), Size = new Size(366, 60) };
            oPilot.Click += (s, e) => { app.SetMode("piloto"); RefreshLive(); };
            oTv.Click += (s, e) => { app.SetMode("transmissao"); RefreshLive(); };
            p.Controls.Add(oPilot); p.Controls.Add(oTv);

            // overlay: duas chaves, cada uma com o atalho ao lado (v4.3: sem a demonstração)
            p.Controls.Add(CapLbl("Overlay", 26, 254));
            tShow = Tile(p, 24, 366, "Visível", "Mostra ou esconde todos os widgets.", out kShow);
            tLock = Tile(p, 398, 366, "Travado", "Desligue para arrastar e redimensionar.", out kLock);
            tShow.CheckedChanged += (s, e) => { if (!syncing) { app.SetShowAll(tShow.Checked); RefreshLive(); } };
            tLock.CheckedChanged += (s, e) => { if (!syncing) { app.SetLocked(tLock.Checked); RefreshLive(); } };

            Panel tips = Card(24, 402, 740, 150);
            tips.Controls.Add(CapLbl("No AMS2, uma vez só", 16, 14));
            tips.Controls.Add(Wrap("1.  Opções > Sistema > Memória compartilhada = Project CARS 2\n" +
                                   "2.  Opções > Vídeo > Modo de exibição = Janela sem bordas (em tela cheia nenhum overlay aparece)\n" +
                                   "3.  Destrave, arraste os widgets para o lugar e trave de novo", 16, 38, 710, 66, Fg));
            Label note = Wrap("Fechar esta janela fecha o overlay. Para ficar só com os widgets, minimize.", 16, 112, 710, 22, Dim);
            note.Font = Lz.Small; tips.Controls.Add(note);
            p.Controls.Add(tips);

            Button bArr = Btn("Arrumar widgets na tela", 24, 572, 220, true);
            bArr.Click += (s, e) => { app.SetLocked(false); ShowPage("layout"); RefreshLive(); };
            Button bRest = Btn("Restaurar tudo", 252, 572, 140, false);
            bRest.Click += (s, e) => { app.RestoreView(); RefreshLive(); };
            kRestore = new KeyChip { Location = new Point(400, 578) };
            // v5.6: abre no navegador a página com as voltas gravadas
            Button bAna = Btn("Análise de voltas", 604, 572, 160, false);
            bAna.Click += (s, e) => { string err = app.OpenAnalysis(); if (err != null) MessageBox.Show(this, err, "AMS2 Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information); RefreshLive(); };
            p.Controls.Add(bAna);
            ovCost = Lbl("", 520, 611, Lz.Faint, Lz.Small); ovCost.AutoSize = false; ovCost.Size = new Size(244, 20); ovCost.TextAlign = ContentAlignment.MiddleRight;
            p.Controls.Add(bArr); p.Controls.Add(bRest); p.Controls.Add(kRestore); p.Controls.Add(ovCost);
            return p;
        }

        /// <summary>Bloco com título, descrição, chave de liga e desliga e o atalho da ação.</summary>
        CheckBox Tile(Panel page, int x, int w, string title, string desc, out KeyChip key)
        {
            Panel t = Card(x, 276, w, 116);
            t.Controls.Add(Lbl(title, 14, 12, Fg, FBold));
            CheckBox sw = Chk("", w - 14 - 36, 10);
            t.Controls.Add(sw);
            Label d = Wrap(desc, 14, 38, w - 28, 42, Dim); d.Font = Lz.Small; t.Controls.Add(d);
            key = new KeyChip { Location = new Point(14, 82) };
            t.Controls.Add(key);
            page.Controls.Add(t);
            return sw;
        }

        static Panel Card(int x, int y, int w, int h)
        {
            return new RoundPanel { Location = new Point(x, y), Size = new Size(w, h) };
        }

        static string KeyOrNone(string k) { return string.IsNullOrEmpty(k) ? "sem tecla" : k; }

        void RefreshLive()
        {
            RefreshBroadcast();
            string st = app.StatusText();
            Color col = Warn;
            string hint = "Abra o jogo e entre na pista. O overlay conecta sozinho.";
            if (app.DemoMode) { col = Acc; hint = "Os widgets mostram uma corrida falsa. Desligue a demonstração para ver os dados do jogo."; }
            else if (app.reader.WrongFormat) { col = Bad; hint = "O jogo está no formato Project CARS 1. Em Opções > Sistema, mude Memória compartilhada para Project CARS 2 (se nada mudar, reinicie o jogo)."; }
            else if (app.reader.Connected && app.reader.Live) { col = Ok; hint = app.reader.Data.InGame ? "Recebendo dados do jogo." : "Conectado. Os widgets aparecem quando você entrar na pista."; }
            else if (app.reader.Connected) { col = Warn; hint = "Memória encontrada, mas sem atualização (jogo pausado ou no menu)."; }
            gameStatus.Text = st; gameDot.Color = col; gameHint.Text = hint;

            navCost.Text = app.CpuPercent < 0 ? "medindo o custo" : string.Format(CultureInfo.InvariantCulture, "{0:0.0}% de um núcleo", app.CpuPercent);
            ovCost.Text = app.CpuPercent < 0 ? "" : string.Format(CultureInfo.InvariantCulture, "{0:0} envios por segundo", app.SentPerSec);
            navState.Text = app.DemoMode ? "Demonstração" : (app.ShowAll ? "Rodando" : "Widgets ocultos");
            navDot.Color = app.DemoMode ? Acc : (app.ShowAll ? Ok : Warn);

            bool tv = app.Mode == "transmissao";
            string km = app.KeyText(6);
            if (oPilot.Selected == tv || oPilot.KeyText != (tv ? "" : km) || oTv.KeyText != (tv ? km : ""))
            {
                oPilot.KeyText = tv ? "" : km; oTv.KeyText = tv ? km : "";
                oPilot.Selected = !tv; oTv.Selected = tv;
                oPilot.Invalidate(); oTv.Invalidate();
            }
            syncing = true;
            try { tShow.Checked = app.ShowAll; tLock.Checked = app.Locked; }
            finally { syncing = false; }
            kShow.Text = KeyOrNone(app.KeyText(2)); kLock.Text = KeyOrNone(app.KeyText(1)); kRestore.Text = KeyOrNone(app.KeyText(7));

            if (bcMode != null) bcMode.Text = tv ? "Voltar ao modo piloto" : "Mostrar na tela (modo TV)";
            if (lockHint != null) lockHint.Visible = app.Locked;
            if (pages.ContainsKey("layout") && pages["layout"].Visible && !dragging) canvas.Invalidate();
            if (!loading && pages.ContainsKey("widgets") && pages["widgets"].Visible && selected != null)
            {
                if (!numX.Focused && !numY.Focused)
                {
                    loading = true;
                    try
                    {
                        SetNum(numX, cfg.GetI(selected.P.Key, "x", selected.Left)); SetNum(numY, cfg.GetI(selected.P.Key, "y", selected.ContentTop));
                        sldScale.Value = (int)Math.Round(cfg.GetF(selected.P.Key, "escala", selected.P.DefScale) * 100); // pode ter mudado pela roda do mouse
                    }
                    finally { loading = false; }
                }
                if (!previewTimer.Enabled) UpdatePreview(); // o timer da prévia anda sozinho; aqui só religa
            }
        }
    }
}
