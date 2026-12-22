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
        // ------------------------------------------------------------ GERAL
        NumericUpDown gScale, gOpacity;
        ComboBox gFps;
        CheckBox gHide, gFocus, gStartup, gPanel, gTaskbar, gToast;

        Panel BuildGeneral()
        {
            Panel p = Page("Geral", "Opções que valem para todos os widgets.");
            Panel c = Card(24, 90, 740, 310);
            c.Controls.Add(Lbl("Tamanho de todos os widgets (%)", 16, 18, Fg, null));
            gScale = Num(600, 14, 110, 40, 300, 0, 5); c.Controls.Add(gScale);
            gScale.ValueChanged += (s, e) => { if (loading) return; cfg.Set("geral", "escala", (float)gScale.Value / 100f); Changed(); };
            c.Controls.Add(Lbl("Opacidade (%)", 16, 52, Fg, null));
            gOpacity = Num(600, 48, 110, 20, 100, 0, 5); c.Controls.Add(gOpacity);
            gOpacity.ValueChanged += (s, e) => { if (loading) return; cfg.Set("geral", "opacidade", (float)gOpacity.Value / 100f); Changed(); };
            c.Controls.Add(Lbl("Atualizações por segundo", 16, 86, Fg, null));
            gFps = new ComboBox { Location = new Point(600, 82), Width = 110, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Bg3, ForeColor = Fg, FlatStyle = FlatStyle.Flat };
            gFps.Items.AddRange(new object[] { "15", "20", "30", "45", "60" });
            gFps.SelectedIndexChanged += (s, e) => { if (loading || gFps.SelectedItem == null) return; app.SetFps(int.Parse((string)gFps.SelectedItem)); };
            c.Controls.Add(gFps);

            gHide = Chk("Esconder os widgets no menu e com o jogo pausado", 16, 124);
            gHide.CheckedChanged += (s, e) => { if (loading) return; cfg.Set("geral", "ocultar_fora_da_pista", gHide.Checked); Changed(); };
            gFocus = Chk("Esconder os widgets quando o AMS2 não está na frente (Alt+Tab)", 16, 154); // v4.4
            gFocus.CheckedChanged += (s, e) => { if (loading) return; cfg.Set("geral", "ocultar_fora_do_foco", gFocus.Checked); Changed(); };
            gStartup = Chk("Iniciar com o Windows", 16, 184);
            gStartup.CheckedChanged += (s, e) => { if (loading) return; if (gStartup.Checked != app.StartupEnabled()) app.ToggleStartup(); };
            gPanel = Chk("Abrir este painel ao iniciar (só com o jogo fechado)", 16, 214);
            gPanel.CheckedChanged += (s, e) => { if (loading) return; cfg.Set("geral", "abrir_painel", gPanel.Checked); Changed(); };
            gTaskbar = Chk("Mostrar na barra de tarefas (botão direito no ícone > Fixar na barra de tarefas)", 16, 244);
            gTaskbar.CheckedChanged += (s, e) =>
            {
                if (loading) return;
                cfg.Set("geral", "barra_de_tarefas", gTaskbar.Checked); cfg.Save();
            };
            gToast = Chk("Aviso rápido na tela ao usar um atalho (ex.: \"Widgets ocultos\")", 16, 274);
            gToast.CheckedChanged += (s, e) => { if (loading) return; cfg.Set("geral", "avisos", gToast.Checked); cfg.Save(); };
            c.Controls.Add(gHide); c.Controls.Add(gFocus); c.Controls.Add(gStartup); c.Controls.Add(gPanel); c.Controls.Add(gTaskbar); c.Controls.Add(gToast);
            p.Controls.Add(c);

            Button bIni = Btn("Abrir overlay.ini", 24, 416, 170, false);
            bIni.Click += (s, e) => Process.Start("notepad.exe", "\"" + cfg.Path + "\"");
            Button bReload = Btn("Recarregar overlay.ini", 204, 416, 190, false);
            bReload.Click += (s, e) => { app.ReloadConfig(); app.ApplyHotkeys(); LoadAll(); };
            Button bFolder = Btn("Abrir pasta do programa", 404, 416, 200, false);
            bFolder.Click += (s, e) => Process.Start("explorer.exe", "\"" + app.baseDir.TrimEnd('\\') + "\"");
            p.Controls.Add(bIni); p.Controls.Add(bReload); p.Controls.Add(bFolder);
            // v3.4: backup, troca de PC ou layout pronto
            Button bExp = Btn("Exportar configurações", 24, 456, 200, false);
            bExp.Click += (s, e) => ExportConfig();
            Button bImp = Btn("Importar configurações", 234, 456, 200, false);
            bImp.Click += (s, e) => ImportConfig();
            p.Controls.Add(bExp); p.Controls.Add(bImp);
            p.Controls.Add(Wrap("As opções ficam no overlay.ini, ao lado do programa. Se editar o arquivo na mão, use \"Recarregar\". " +
                                "Exportar guarda posições, tamanhos, opções, atalhos, mapas aprendidos e melhores voltas num arquivo .ams2cfg. " +
                                "Numa versão nova aberta em outra pasta, as configurações vêm sozinhas da pasta anterior.", 26, 502, 740, 66, Dim));
            return p;
        }

        void ExportConfig()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = "Exportar configurações do AMS2 Overlay";
                d.Filter = "Configurações do AMS2 Overlay (*.ams2cfg)|*.ams2cfg";
                d.FileName = "AMS2Overlay-config-" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".ams2cfg";
                d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    int n = ConfigTransfer.Export(app.baseDir, cfg, d.FileName);
                    MessageBox.Show(this, "Configurações exportadas (" + n + " arquivos):\n" + d.FileName + "", "AMS2 Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show(this, "Não deu para exportar: " + ex.Message, "AMS2 Overlay", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void ImportConfig()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Importar configurações do AMS2 Overlay";
                d.Filter = "Configurações do AMS2 Overlay (*.ams2cfg)|*.ams2cfg";
                d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!Confirm("Trocar as configurações atuais (posições, tamanhos, opções e atalhos) pelas do arquivo?\n\nUma cópia das atuais fica em overlay.ini.antes-importar.")) return;
                ConfigTransfer.ImportResult r = ConfigTransfer.Import(app.baseDir, cfg, d.FileName);
                if (!r.Ok) { MessageBox.Show(this, r.Error, "AMS2 Overlay", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                app.ReloadConfig(); app.ApplyHotkeys(); LoadAll();
                MessageBox.Show(this, "Configurações importadas." + (r.NewFiles > 0 ? "\n" + r.NewFiles + " mapas/voltas novos entraram (os que já existiam ficaram)." : ""), "AMS2 Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        void LoadGeneral()
        {
            SetNum(gScale, (decimal)Math.Round(cfg.GetF("geral", "escala", 1f) * 100));
            SetNum(gOpacity, (decimal)Math.Round(cfg.GetF("geral", "opacidade", 1f) * 100));
            string fps = cfg.GetI("geral", "fps", 30).ToString(CultureInfo.InvariantCulture);
            gFps.SelectedItem = gFps.Items.Contains(fps) ? fps : "30";
            gHide.Checked = cfg.GetB("geral", "ocultar_fora_da_pista", true);
            gFocus.Checked = cfg.GetB("geral", "ocultar_fora_do_foco", true);
            gStartup.Checked = app.StartupEnabled();
            gPanel.Checked = cfg.GetB("geral", "abrir_painel", true);
            gTaskbar.Checked = InTaskbar;
            gToast.Checked = cfg.GetB("geral", "avisos", true);
            LoadBroadcast();
            snap.Checked = cfg.GetB("geral", "grade_layout", true);
        }
    }
}
