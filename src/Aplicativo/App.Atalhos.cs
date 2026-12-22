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
        /// <summary>Mostra um aviso por ~2 s no alto da tela (desligável em Geral).</summary>
        internal void Toast(string text, string sub, Color color)
        {
            if (Program.TestMode || !cfg.GetB("geral", "avisos", true)) return;
            toastP.Text = text; toastP.Sub = sub ?? ""; toastP.Color = color;
            toastUntil = sw.Elapsed.TotalSeconds + 2.2;
            toastDirty = true;
        }

        /// <summary>Atalho pronto para mostrar ("Ctrl + Alt + O"), ou vazio.</summary>
        internal string KeyText(int id) { string s = Label(id); return s.Length == 0 ? "" : Hotkeys.Display(s); }
        ToolStripMenuItem restoreItem;
        readonly Dictionary<string, ToolStripMenuItem> widgetItems = new Dictionary<string, ToolStripMenuItem>();
        ToolStripMenuItem scaleMenu, opacityMenu, fpsMenu;

        internal bool Locked { get { return locked; } }
        internal bool ShowAll { get { return showAll; } }
        internal bool DemoMode { get { return demoMode; } }
        /// <summary>"piloto" (widgets de pilotagem) ou "transmissao" (gráficos de TV na tela).</summary>
        internal string Mode { get { return cfg.Get("geral", "modo", "piloto") == "transmissao" ? "transmissao" : "piloto"; } }

        /// <summary>
        /// Registra os atalhos do overlay.ini. v4.4: todos valem só com o AMS2 em primeiro plano (registrados só enquanto
        /// ele está na frente), para o Ctrl+W, Ctrl+T etc. continuarem normais nos outros programas. Exceção: "Abrir este
        /// painel" com Ctrl/Alt. geral.atalhos_em_tudo = 1 faz valer em tudo. Devolve os que falharam (usados por outro programa).
        /// </summary>
        internal List<string> ApplyHotkeys()
        {
            hk.UnregisterAll();
            hotkeysSuspended = false;
            gameOnly.Clear(); gameOnlyOn = false; lastFgKeys = new IntPtr(-1);
            List<string> failed = new List<string>();
            HotkeyState.Clear();
            bool everywhere = Hotkeys.Everywhere(cfg);
            List<KeyPoller.Bind> polled = new List<KeyPoller.Bind>();
            foreach (Hotkeys.Action a in Hotkeys.All)
            {
                uint mods; Keys key;
                string s = Hotkeys.Get(cfg, a);
                if (string.IsNullOrEmpty(s) || s == Hotkeys.None) { HotkeyState[a.Id] = HkState.Off; continue; }
                int jdev, jcode;
                if (JoyInput.Parse(s, out jdev, out jcode))
                {
                    // botão ou d-pad do volante (v4.0): lido direto, com o AMS2 na frente
                    polled.Add(new KeyPoller.Bind { Id = a.Id, Joy = jdev == JoyInput.AnyDev ? JoyInput.AnyBind : jdev + 1, Code = jcode });
                    HotkeyState[a.Id] = HkState.GameOnly;
                    continue;
                }
                if (!Hotkeys.Parse(s, out mods, out key)) { HotkeyState[a.Id] = HkState.Invalid; continue; }
                polled.Add(new KeyPoller.Bind { Id = a.Id, Mods = mods, Key = key }); // no jogo, todos valem pela leitura direta
                // v4.4: só "Abrir este painel" (com Ctrl/Alt) vale fora do jogo, salvo a opção de valer em tudo
                if (everywhere || (a.Id == 4 && Hotkeys.IsGlobal(mods)))
                {
                    bool ok = Program.TestMode || hk.Register(a.Id, mods, key);
                    HotkeyState[a.Id] = ok ? HkState.Active : HkState.Busy;
                    if (!ok) failed.Add(Hotkeys.Display(s));
                }
                else
                {
                    gameOnly.Add(new Bind { Id = a.Id, Mods = mods, Key = key });
                    HotkeyState[a.Id] = HkState.GameOnly;
                }
            }
            poller.SetBinds(polled.ToArray());
            UpdateShortcutLabels();
            return failed;
        }

        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        /// <summary>A janela em primeiro plano é do AMS2? (consulta o nome do processo só quando a janela muda)</summary>
        bool IsGameWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            int pid;
            GetWindowThreadProcessId(hwnd, out pid);
            if (pid <= 0) return false;
            if (pid == gamePid) return true;
            IntPtr h = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if (h == IntPtr.Zero) return false;
            try
            {
                StringBuilder sb = new StringBuilder(512);
                int size = sb.Capacity;
                if (!QueryFullProcessImageName(h, 0, sb, ref size)) return false;
                string exe = Path.GetFileNameWithoutExtension(sb.ToString());
                bool game = exe.Equals("AMS2AVX", StringComparison.OrdinalIgnoreCase) || exe.Equals("AMS2", StringComparison.OrdinalIgnoreCase);
                if (game) gamePid = pid;
                return game;
            }
            finally { CloseHandle(h); }
        }

        /// <summary>
        /// Com o AMS2 em primeiro plano: liga a leitura direta do teclado (o jogo bloqueia os atalhos registrados no
        /// Windows) e registra as teclas "só no jogo". Quando ele sai da frente, desliga a leitura e solta essas teclas.
        /// </summary>
        void UpdateGameKeys(IntPtr fg)
        {
            if (fg == lastFgKeys) return;
            lastFgKeys = fg;
            bool game = IsGameWindow(fg);
            poller.Active = game && !hotkeysSuspended;
            if (hotkeysSuspended || gameOnly.Count == 0) return;
            if (game && !gameOnlyOn)
            {
                foreach (Bind b in gameOnly) HotkeyState[b.Id] = hk.Register(b.Id, b.Mods, b.Key) ? HkState.GameOnly : HkState.GameOnlyBusy;
                gameOnlyOn = true;
            }
            else if (!game && gameOnlyOn)
            {
                foreach (Bind b in gameOnly) hk.Unregister(b.Id);
                gameOnlyOn = false;
            }
        }

        /// <summary>Solta os atalhos enquanto o painel captura uma combinação nova.</summary>
        internal void SuspendHotkeys() { hk.UnregisterAll(); gameOnlyOn = false; hotkeysSuspended = true; poller.Active = false; }
        internal bool HotkeysSuspended { get { return hotkeysSuspended; } }

        void UpdateShortcutLabels()
        {
            if (lockItem == null) return;
            lockItem.ShortcutKeyDisplayString = Label(1);
            showItem.ShortcutKeyDisplayString = Label(2);
            modeItem.ShortcutKeyDisplayString = Label(6);
            restoreItem.ShortcutKeyDisplayString = Label(7);
            panelItem.ShortcutKeyDisplayString = Label(4);
        }

        string Label(int id)
        {
            foreach (Hotkeys.Action a in Hotkeys.All)
                if (a.Id == id) { string s = Hotkeys.Get(cfg, a); return s == Hotkeys.None ? "" : s; }
            return "";
        }

        /// <param name="polled">Veio da leitura direta do teclado (true) ou do registro do Windows (false).</param>
        /// <param name="time">Hora do aperto (ms do relógio do Windows), para não executar duas vezes o mesmo aperto.</param>
        void OnHotkey(int id, bool polled, int time)
        {
            bool accepted = dedupe.Accept(id, polled, time);
            LogHotkey(id, polled, accepted);
            if (!accepted) return;
            if (id == 1) SetLocked(!locked);
            else if (id == 2) { showAll = !showAll; Refresh(); }
            else if (id == 4) ShowPanel();
            else if (id == 5 && bstate != null) bstate.ShowResults = !bstate.ShowResults;
            else if (id == 12) { cfg.Set("tv_torre", TvResultPainter.NameKey, TvResultPainter.Siglas(cfg) ? "nome" : "sigla"); cfg.Save(); Refresh(); }
            else if (id == 6) SetMode(Mode == "transmissao" ? "piloto" : "transmissao");
            else if (id == 7) RestoreView();
            else if (id >= 8 && id <= 11) { MfdPainter.Nav(cfg, id == 8 ? 1 : (id == 9 ? -1 : 0), id == 10 ? -1 : (id == 11 ? 1 : 0)); }
            ToastFor(id);
        }

        /// <summary>Retorno visual de cada atalho: o que mudou e como desfazer.</summary>
        void ToastFor(int id)
        {
            switch (id)
            {
                case 1:
                    if (locked) Toast("Widgets travados", "", Theme.Accent);
                    else Toast("Widgets destravados", "Arraste para mover  ·  " + KeyText(1) + " trava de novo", Theme.Yellow);
                    break;
                case 2:
                    if (showAll) Toast("Widgets visiveis", "", Theme.Accent);
                    else Toast("Widgets ocultos", KeyText(2) + " mostra de novo  ·  " + KeyText(7) + " restaura tudo", Theme.Yellow);
                    break;
                case 3:
                    if (demoMode) Toast("Demonstracao ligada", "Corrida falsa  ·  " + KeyText(3) + " desliga", Theme.Yellow);
                    else Toast("Demonstracao desligada", "Dados do jogo", Theme.Accent);
                    break;
                case 5:
                    Toast(bstate != null && bstate.ShowResults ? "Classificação na tela" : "Classificação escondida", "", Theme.Accent);
                    break;
                case 12:
                    Toast(TvResultPainter.Siglas(cfg) ? "Classificação: siglas" : "Classificação: nomes inteiros", KeyText(12) + " troca de novo", Theme.Accent);
                    break;
                case 6:
                    Toast(Mode == "transmissao" ? "Modo transmissao (TV)" : "Modo piloto", KeyText(6) + " troca de novo", Theme.Accent);
                    break;
                case 7:
                    Toast("Widgets restaurados", "Modo piloto, dados do jogo, tudo visivel", Theme.Green);
                    break;
            }
        }

        /// <summary>Diagnóstico: cada atalho recebido vai para atalhos.log (por qual caminho e quem estava na frente).</summary>
        void LogHotkey(int id, bool polled, bool accepted)
        {
            if (!Program.Teste) return; // v4.1: diagnóstico só no app de teste; o prod fica só com o essencial
            try
            {
                string path = Path.Combine(baseDir, "atalhos.log");
                FileInfo fi = new FileInfo(path);
                if (fi.Exists && fi.Length > 200 * 1024) fi.Delete();
                string name = "id " + id;
                foreach (Hotkeys.Action a in Hotkeys.All) if (a.Id == id) name = a.Key;
                bool game = IsGameWindow(GetForegroundWindow());
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + name.PadRight(10) +
                    (polled ? "leitura direta do teclado" : "registro do Windows      ") + (game ? "  AMS2 na frente" : "  outro programa na frente") +
                    (accepted ? "" : "  (mesmo aperto pelo outro caminho: ignorado)") + Environment.NewLine);
            }
            catch { }
        }
    }
}
