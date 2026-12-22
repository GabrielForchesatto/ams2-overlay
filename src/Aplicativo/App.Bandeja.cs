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
        internal void ShowPanel()
        {
            if (panel == null || panel.IsDisposed) panel = new PanelForm(this);
            if (!panel.Visible) panel.Show();
            if (panel.WindowState == FormWindowState.Minimized) panel.WindowState = FormWindowState.Normal;
            panel.Activate();
            panel.BringToFront();
            // Pedido pela leitura direta do teclado (jogo na frente), o Windows não deixa o painel tomar o foco.
            // Então ele só passa para cima das outras janelas, sem ativar; um clique nele ativa.
            if (GetForegroundWindow() != panel.Handle)
            {
                const uint flags = 0x1 | 0x2 | 0x10 | 0x40; // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE | SWP_SHOWWINDOW
                SetWindowPos(panel.Handle, new IntPtr(-1), 0, 0, 0, 0, flags); // HWND_TOPMOST
                SetWindowPos(panel.Handle, new IntPtr(-2), 0, 0, 0, 0, flags); // HWND_NOTOPMOST: fica no topo das janelas comuns
            }
        }

        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

        static bool GameRunning()
        {
            foreach (string n in new[] { "AMS2AVX", "AMS2" })
            {
                Process[] ps = Process.GetProcessesByName(n);
                bool any = ps.Length > 0;
                foreach (Process p in ps) p.Dispose();
                if (any) return true;
            }
            return false;
        }

        /// <summary>Liga (ou religa) o servidor local das páginas de transmissão.</summary>
        internal void StartBroadcast()
        {
            if (broadcast != null) { broadcast.Dispose(); broadcast = null; }
            if (cfg.GetB("transmissao", "ativo", true)) StartServer(false);
        }

        void StartServer(bool analysisOnly)
        {
            if (broadcast != null) { broadcast.Dispose(); broadcast = null; }
            broadcast = new BroadcastServer(Path.Combine(baseDir, "transmissao"), cfg.GetI("transmissao", "porta", 8790)) { LapsDir = LapsDir, AnalysisOnly = analysisOnly };
            broadcast.Start();
        }

        /// <summary>v5.6: pasta das voltas gravadas, ao lado do exe.</summary>
        string LapsDir { get { return Path.Combine(baseDir, "voltas"); } }

        /// <summary>
        /// v5.6: abre a Análise de voltas no navegador. Com a transmissão desligada, sobe o servidor só para esta página.
        /// Devolve o motivo quando não dá para abrir, ou nulo.
        /// </summary>
        internal string OpenAnalysis()
        {
            if (broadcast == null || !broadcast.Running) StartServer(!cfg.GetB("transmissao", "ativo", true));
            if (broadcast == null || !broadcast.Running)
                return "A porta " + cfg.GetI("transmissao", "porta", 8790) + " está em uso por outro programa. Feche o outro programa, ou troque a linha porta em [transmissao] no overlay.ini, e tente de novo.";
            try { Process.Start(BroadcastUrl("analise.html")); return null; }
            catch (Exception ex) { return "Não deu para abrir o navegador: " + ex.Message; }
        }

        internal string BroadcastUrl(string page)
        {
            return "http://localhost:" + cfg.GetI("transmissao", "porta", 8790) + "/transmissao/" + page;
        }
        internal void LaunchGame()
        {
            try { Process.Start("steam://rungameid/1066890"); }
            catch (Exception ex) { MessageBox.Show("Nao consegui abrir o AMS2 pela Steam: " + ex.Message, "AMS2 Overlay"); }
        }

        void BuildTray()
        {
            using (Bitmap b = Program.Logo(32)) tray.Icon = Icon.FromHandle(b.GetHicon());
            tray.Text = Program.Teste ? "AMS2 Overlay TESTE" : "AMS2 Overlay";
            ContextMenuStrip m = new ContextMenuStrip();
            statusItem = new ToolStripMenuItem("AMS2 Overlay " + Program.VersionLabel) { Enabled = false };
            m.Items.Add(statusItem);
            m.Items.Add(new ToolStripSeparator());
            panelItem = new ToolStripMenuItem("Abrir painel...", null, (s, e) => ShowPanel());
            panelItem.Font = new Font(panelItem.Font, FontStyle.Bold);
            m.Items.Add(panelItem);
            m.Items.Add(new ToolStripMenuItem("Análise de voltas", null, (s, e) => { string err = OpenAnalysis(); if (err != null) MessageBox.Show(err, "AMS2 Overlay"); }));
            lockItem = new ToolStripMenuItem("Travar overlays", null, (s, e) => SetLocked(!locked));
            showItem = new ToolStripMenuItem("Mostrar overlays", null, (s, e) => { showAll = !showAll; Refresh(); });
            restoreItem = new ToolStripMenuItem("Restaurar: mostrar todos os widgets", null, (s, e) => RestoreView());
            modeItem = new ToolStripMenuItem("Modo transmissao (graficos de TV na tela)", null, (s, e) => SetMode(Mode == "transmissao" ? "piloto" : "transmissao"));
            m.Items.Add(lockItem); m.Items.Add(showItem); m.Items.Add(restoreItem); m.Items.Add(modeItem); // v4.3: sem os itens de demonstração

            ToolStripMenuItem wmenu = new ToolStripMenuItem("Widgets");
            foreach (OverlayWindow w in wins)
            {
                OverlayWindow ww = w;
                ToolStripMenuItem it = new ToolStripMenuItem(w.P.Title, null, (s, e) =>
                {
                    cfg.Set(ww.P.Key, "ativo", !cfg.GetB(ww.P.Key, "ativo", true));
                    cfg.Save(); Refresh();
                });
                widgetItems[w.P.Key] = it;
                wmenu.DropDownItems.Add(it);
            }
            m.Items.Add(wmenu);

            scaleMenu = Choice("Tamanho", "escala", new float[] { 0.75f, 0.9f, 1f, 1.1f, 1.25f, 1.5f, 1.75f, 2f }, true);
            opacityMenu = Choice("Opacidade", "opacidade", new float[] { 0.5f, 0.65f, 0.8f, 0.9f, 1f }, true);
            fpsMenu = Choice("Atualizacoes por segundo", "fps", new float[] { 15, 20, 30, 45, 60 }, false);
            m.Items.Add(scaleMenu); m.Items.Add(opacityMenu); m.Items.Add(fpsMenu);

            hideItem = new ToolStripMenuItem("Ocultar fora da pista", null, (s, e) =>
            {
                cfg.Set("geral", "ocultar_fora_da_pista", !cfg.GetB("geral", "ocultar_fora_da_pista", true)); cfg.Save(); Refresh();
            });
            m.Items.Add(hideItem);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Abrir configuracao (overlay.ini)", null, (s, e) => Process.Start("notepad.exe", "\"" + cfg.Path + "\"")));
            m.Items.Add(new ToolStripMenuItem("Recarregar configuracao", null, (s, e) => ReloadConfig()));
            m.Items.Add(new ToolStripMenuItem("Restaurar posicoes padrao", null, (s, e) => ResetPositions()));
            startupItem = new ToolStripMenuItem("Iniciar com o Windows", null, (s, e) => ToggleStartup());
            m.Items.Add(startupItem);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Sair", null, (s, e) => Quit()));
            m.Opening += (s, e) => Refresh();
            tray.ContextMenuStrip = m;
            tray.DoubleClick += (s, e) => ShowPanel();
            tray.Visible = !Program.TestMode;
            Refresh();
        }

        ToolStripMenuItem Choice(string title, string key, float[] values, bool percent)
        {
            ToolStripMenuItem menu = new ToolStripMenuItem(title);
            foreach (float v in values)
            {
                float vv = v;
                string label = percent ? ((int)Math.Round(v * 100)) + "%" : ((int)v).ToString();
                ToolStripMenuItem it = new ToolStripMenuItem(label, null, (s, e) =>
                {
                    if (percent) cfg.Set("geral", key, vv); else cfg.Set("geral", key, (int)vv);
                    cfg.Save();
                    if (key == "fps") timer.Interval = Math.Max(10, 1000 / (int)vv);
                    Refresh();
                });
                it.Tag = v;
                menu.DropDownItems.Add(it);
            }
            menu.Tag = key;
            return menu;
        }

        /// <summary>Nome no "Iniciar com o Windows" (v4.1: cada canal tem o seu).</summary>
        static string RunName { get { return Program.Teste ? "AMS2Overlay Teste" : "AMS2Overlay"; } }

        internal bool StartupEnabled()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null;
        }
        internal void ToggleStartup()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (k == null) return;
                if (k.GetValue(RunName) != null) k.DeleteValue(RunName);
                else k.SetValue(RunName, "\"" + Application.ExecutablePath + "\" --bandeja"); // com o Windows: sem abrir o painel
            }
            Refresh();
        }
    }
}
