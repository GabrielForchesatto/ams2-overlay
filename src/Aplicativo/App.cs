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
    sealed partial class App : ApplicationContext
    {
        internal readonly string baseDir;
        internal readonly Config cfg;
        internal readonly SharedMemoryReader reader = new SharedMemoryReader();
        DemoSource demo;
        readonly Tracker tracker, demoTracker = new Tracker(null);
        readonly LapRecorder laps; // v5.6: voltas gravadas para a Análise de voltas
        internal readonly Ctx ctx = new Ctx();
        internal readonly List<OverlayWindow> wins = new List<OverlayWindow>();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly HotkeyWindow hk = new HotkeyWindow();
        KeyPoller poller;                                   // leitura direta do teclado com o AMS2 na frente
        readonly HotkeyDedupe dedupe = new HotkeyDedupe();
        internal BroadcastServer broadcast;
        internal BroadcastState bstate;   // criado no construtor; usado pela tela e pelo servidor
        double lastBroadcast;
        readonly Stopwatch sw = Stopwatch.StartNew();
        readonly EventWaitHandle showPanelEvent;
        PanelForm panel;
        double last, acc, lastSlow, lastTop, lastCpuMs;
        int lastSent;
        /// <summary>Custo medido do overlay: % de um núcleo e imagens enviadas à tela por segundo.</summary>
        internal double CpuPercent = -1, SentPerSec;
        IntPtr lastForeground;
        IntPtr frontChecked = new IntPtr(-1); bool frontIsGame;
        /// <summary>v4.4: o AMS2 está em primeiro plano? Consulta o processo só quando a janela da frente muda.</summary>
        bool GameInFront()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg != frontChecked) { frontChecked = fg; frontIsGame = IsGameWindow(fg); }
            return frontIsGame;
        }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        bool locked, showAll = true, demoMode, warnedFormat, hotkeysSuspended;
        /// <summary>Resultado do último registro de cada atalho (id → registrado).</summary>
        /// <summary>Situação de cada atalho (id → estado), para o painel.</summary>
        internal readonly Dictionary<int, HkState> HotkeyState = new Dictionary<int, HkState>();
        internal enum HkState { Off, Active, GameOnly, GameOnlyBusy, Busy, Invalid }
        sealed class Bind { public int Id; public uint Mods; public Keys Key; }
        readonly List<Bind> gameOnly = new List<Bind>();
        bool gameOnlyOn;
        IntPtr lastFgKeys = new IntPtr(-1);
        int gamePid = -1;
        ToolStripMenuItem statusItem, lockItem, showItem, hideItem, startupItem, panelItem, modeItem;
        // demonstração da transmissão (corrida falsa + modo TV) e o que estava ligado antes dela
        bool tvDemo, tvDemoPrevDemo, tvDemoResPhase;
        string tvDemoPrevMode;
        double tvDemoStart;
        double forceShowUntil; // "restaurar": até quando mostrar os widgets mesmo fora da pista
        bool migrateBase;      // primeira vez com a escala pelo monitor: reposiciona mantendo as bordas

        /// <summary>Tipo da sessão atual para a regra "aparece em" (nulo = sessão desconhecida: mostra).</summary>
        static string SessionKey(SharedMemory d)
        {
            switch (d.mSessionState)
            {
                case SM.SESSION_PRACTICE: case SM.SESSION_TEST: case SM.SESSION_TIME_ATTACK: return SessTreino;
                case SM.SESSION_QUALIFY: return SessQuali;
                case SM.SESSION_FORMATION_LAP: case SM.SESSION_RACE: return SessCorrida;
                default: return null;
            }
        }

        internal void SetMode(string mode)
        {
            cfg.Set("geral", "modo", mode == "transmissao" ? "transmissao" : "piloto");
            cfg.Save();
            Refresh();
        }

        public App(string baseDir, EventWaitHandle showPanelEvent, bool quiet)
        {
            this.baseDir = baseDir;
            this.showPanelEvent = showPanelEvent;
            string ini = Path.Combine(baseDir, "overlay.ini");
            // v3.4: versão nova extraída em outra pasta traz as configurações da pasta anterior; e esta pasta fica anotada
            string importedFrom = Program.TestMode ? null : ConfigTransfer.ImportFromPrevious(baseDir);
            if (!Program.TestMode) ConfigTransfer.Remember(baseDir);
            bool firstRun = !File.Exists(ini);
            cfg = new Config(ini);
            tracker = new Tracker(Path.Combine(baseDir, "melhores-voltas"));
            laps = new LapRecorder(LapsDir);
            ctx.Cfg = cfg;

            RecoverFromTvDemo(cfg);
            // escala pelo monitor (v1.14): numa instalação antiga, os widgets crescem mantendo a borda mais próxima
            if (!cfg.Has("geral", "escala_base")) { cfg.Set("geral", "escala_base", "auto"); migrateBase = !firstRun; }
            // visual 2.0: guarda uma cópia do overlay.ini antigo e reacomoda o layout uma vez
            if (!cfg.Has("geral", "visual"))
            {
                if (!firstRun) { migrateV2 = true; try { File.Copy(ini, ini + ".antes-2.0", false); } catch { } }
                cfg.Set("geral", "visual", 2);
            }
            // v2.10: tempos da TV no estilo da lista do jogo. Os padrões antigos (32 px e cabeçalho) gravados no ini viram os
            // novos (26 px, sem cabeçalho); valor que o autor mudou à mão fica. Uma vez só, com cópia do ini antes.
            if (!cfg.Has("geral", "migr_tempos_jogo"))
            {
                if (!firstRun && (cfg.Has("tv_torre", "altura_linha") || cfg.Has("tv_torre", "cabecalho_tempos")))
                {
                    try { File.Copy(ini, ini + ".antes-2.10", false); } catch { }
                    if (cfg.Get("tv_torre", "altura_linha", "") == "32") cfg.Set("tv_torre", "altura_linha", 26);
                    if (cfg.Get("tv_torre", "cabecalho_tempos", "") == "1") cfg.Set("tv_torre", "cabecalho_tempos", false);
                }
                cfg.Set("geral", "migr_tempos_jogo", 1);
            }
            locked = !firstRun && cfg.GetB("geral", "travado", true);
            // v4.3: a demonstração saiu do que o usuário vê; só os testes (TestMode) ainda a usam. Quem estava com ela ligada no
            // overlay.ini volta aos dados do jogo, uma vez só (marca migr_sem_demo), com cópia do ini antes.
            if (!Program.TestMode && !cfg.Has("geral", "migr_sem_demo"))
            {
                if (!firstRun && (cfg.GetB("geral", "demo", false) || cfg.GetB("geral", "demo_tv", false))) { try { File.Copy(ini, ini + ".antes-4.3", false); } catch { } }
                cfg.Set("geral", "demo", false); cfg.Set("geral", "demo_tv", false);
                cfg.Set("geral", "migr_sem_demo", 1);
            }
            // v5.1: sigla ou nome na Classificação da TV (padrão: sigla). Quem já usava o quadro completo continua vendo o nome,
            // e o atalho novo (Ctrl+S) não toma a tecla de outra ação. Uma vez só (marca migr_sigla), com cópia do ini antes.
            if (!cfg.Has("geral", "migr_sigla"))
            {
                bool keepName = !firstRun && cfg.GetB("tv_torre", "quadro_completo", false) && !cfg.Has("tv_torre", TvResultPainter.NameKey);
                bool taken = false;
                foreach (Hotkeys.Action a in Hotkeys.All)
                    if (a.Key != "sigla_nome" && string.Equals(cfg.Get("atalhos", a.Key, ""), "Ctrl+S", StringComparison.OrdinalIgnoreCase)) taken = true;
                taken = taken && !cfg.Has("atalhos", "sigla_nome");
                if (!firstRun && (keepName || taken)) { try { File.Copy(ini, ini + ".antes-5.1", false); } catch { } }
                if (keepName) cfg.Set("tv_torre", TvResultPainter.NameKey, "nome");
                if (taken) cfg.Set("atalhos", "sigla_nome", Hotkeys.None);
                cfg.Set("geral", "migr_sigla", 1);
            }
            // v5.2: o Piloto em foco ganhou a aba dos setores em cima (36 px): sobe o widget para a borda de baixo ficar
            // onde estava. Uma vez só (marca migr_setores), com cópia do ini antes.
            bool hadTab52 = cfg.Has("geral", "migr_setores"); // já tinha a aba de 36 px da 5.2 (para a migração da 5.5)
            if (!cfg.Has("geral", "migr_setores"))
            {
                if (!firstRun && cfg.Has("tv_piloto", "y"))
                {
                    try { File.Copy(ini, ini + ".antes-5.2", false); } catch { }
                    int px = cfg.GetI("tv_piloto", "x", 0), py = cfg.GetI("tv_piloto", "y", 0);
                    float bs, v;
                    string eb = cfg.Get("geral", "escala_base", "auto");
                    if (float.TryParse(eb.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v > 0.3f) bs = v;
                    else bs = OverlayWindow.BaseFor(Screen.FromPoint(new Point(px + 20, py + 20)));
                    float sc = Math.Max(0.4f, bs * cfg.GetF("geral", "escala", 1f) * cfg.GetF("tv_piloto", "escala", 1f));
                    cfg.Set("tv_piloto", "y", Math.Max(0, py - (int)Math.Round(TvFocusPainter.TAB * sc)));
                }
                cfg.Set("geral", "migr_setores", 1);
            }
            // v5.5: a aba dos setores cresceu de 36 para 58 px (diferença para o líder): quem já tinha a aba da 5.2 sobe mais
            // 22 px × escala, para a borda de baixo ficar onde estava. Uma vez só (marca migr_setores_lider), com cópia do ini.
            if (!cfg.Has("geral", "migr_setores_lider"))
            {
                if (!firstRun && hadTab52 && cfg.Has("tv_piloto", "y"))
                {
                    try { File.Copy(ini, ini + ".antes-5.5", false); } catch { }
                    int px = cfg.GetI("tv_piloto", "x", 0), py = cfg.GetI("tv_piloto", "y", 0);
                    float bs, v;
                    string eb = cfg.Get("geral", "escala_base", "auto");
                    if (float.TryParse(eb.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v > 0.3f) bs = v;
                    else bs = OverlayWindow.BaseFor(Screen.FromPoint(new Point(px + 20, py + 20)));
                    float sc = Math.Max(0.4f, bs * cfg.GetF("geral", "escala", 1f) * cfg.GetF("tv_piloto", "escala", 1f));
                    cfg.Set("tv_piloto", "y", Math.Max(0, py - (int)Math.Round((TvFocusPainter.TAB - TvFocusPainter.TAB_52) * sc)));
                }
                cfg.Set("geral", "migr_setores_lider", 1);
            }
            // v5.8: a Classificação ganhou a coluna Pun. e ficou 58 px mais larga: quem a tinha encostada na direita da tela
            // recua só o que passaria da borda. Uma vez só (marca migr_pun_classificacao), com cópia do ini quando muda.
            if (!cfg.Has("geral", "migr_pun_classificacao"))
            {
                if (!firstRun && cfg.Has("classificacao", "x"))
                {
                    int px = cfg.GetI("classificacao", "x", 0), py = cfg.GetI("classificacao", "y", 0);
                    Rectangle scr = Screen.FromPoint(new Point(px + 20, py + 20)).Bounds;
                    float bs;
                    if (!float.TryParse(cfg.Get("geral", "escala_base", "auto").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out bs) || bs <= 0.3f) bs = OverlayWindow.BaseFor(Screen.FromPoint(new Point(px + 20, py + 20)));
                    float sc = Math.Max(0.4f, bs * cfg.GetF("geral", "escala", 1f) * cfg.GetF("classificacao", "escala", 1f)), wm = cfg.GetI("classificacao", "largura", 100) / 100f;
                    int nx = StandingsPainter.KeepOnScreen(px, scr.Left, scr.Right, sc, wm);
                    if (nx != px) { try { File.Copy(ini, ini + ".antes-5.8", false); } catch { } cfg.Set("classificacao", "x", nx); }
                }
                cfg.Set("geral", "migr_pun_classificacao", 1);
            }
            demoMode = Program.TestMode && cfg.GetB("geral", "demo", false);
            // painel de páginas (v4.3): "Página ao abrir" (ultima = continua na que estava)
            string pageStart = cfg.Get("paginas", "pagina_inicial", "ultima");
            if (pageStart != "ultima" && Array.IndexOf(MfdPainter.AllPages, pageStart) >= 0) cfg.Set("paginas", "pagina", pageStart);
            if (demoMode) demo = new DemoSource(StageTrack());
            cfg.GetB("geral", "ocultar_fora_da_pista", true);
            cfg.GetB("transmissao", "ativo", true);
            cfg.GetB("analise", "gravar", true);
            cfg.GetI("transmissao", "porta", 8790);
            cfg.Get("transmissao", "titulo", "Minha Liga");
            cfg.Get("transmissao", "cor", "#1ca6ff");
            cfg.Get("transmissao", "torre_gap", "alternar");
            cfg.GetF("transmissao", "batalha_segundos", 1.0f);
            bstate = new BroadcastState(baseDir);
            StartBroadcast();

            foreach (Painter p in Program.AllPainters())
            {
                cfg.GetB(p.Key, "ativo", p.DefOn);
                cfg.GetF(p.Key, "escala", p.DefScale);
                OverlayWindow w = new OverlayWindow(p, cfg);
                w.Locked = locked;
                wins.Add(w);
            }
            toastW = new OverlayWindow(toastP, cfg);
            cfg.Set("geral", "travado", locked);
            cfg.Set("geral", "demo", demoMode);
            cfg.Save();

            foreach (Hotkeys.Action a in Hotkeys.All) Hotkeys.Get(cfg, a);
            bool openPanel = cfg.GetB("geral", "abrir_painel", true);
            cfg.Save();

            poller = new KeyPoller(hk.Handle, true);
            hk.Pressed += OnHotkey;
            BuildTray();
            List<string> failed = ApplyHotkeys();
            if (failed.Count > 0)
                tray.ShowBalloonTip(5000, "AMS2 Overlay", "Atalho em uso por outro programa: " + string.Join(", ", failed.ToArray()) + ". Troque no painel.", ToolTipIcon.Warning);
            if (importedFrom != null)
            {
                // "Iniciar com o Windows" apontava para o exe da pasta antiga: passa a abrir este
                if (StartupEnabled()) { ToggleStartup(); ToggleStartup(); }
                tray.ShowBalloonTip(6000, "AMS2 Overlay " + Program.Version, "Configurações importadas da versão anterior (" + importedFrom + ").", ToolTipIcon.Info);
            }

            timer.Interval = Math.Max(10, 1000 / Math.Max(5, cfg.GetI("geral", "fps", 30)));
            timer.Tick += Tick;
            timer.Start();

            // Com o jogo aberto, o painel não abre sozinho (roubaria o foco do AMS2).
            if (!quiet && (firstRun || (openPanel && !GameRunning()))) ShowPanel();
            else if (cfg.GetB("geral", "barra_de_tarefas", true))
            {
                // Ícone na barra de tarefas (para poder fixar e abrir o painel), sem ativar a janela.
                panel = new PanelForm(this);
                panel.ShowMinimizedQuiet();
            }
        }


        internal void SetShowAll(bool v) { showAll = v; Refresh(); }

        internal void SetFps(int fps)
        {
            cfg.Set("geral", "fps", fps); cfg.Save();
            timer.Interval = Math.Max(10, 1000 / Math.Max(5, fps));
            Refresh();
        }

        internal void Refresh()
        {
            lockItem.Checked = locked;
            showItem.Checked = showAll;
            modeItem.Checked = Mode == "transmissao";
            hideItem.Checked = cfg.GetB("geral", "ocultar_fora_da_pista", true);
            startupItem.Checked = StartupEnabled();
            foreach (KeyValuePair<string, ToolStripMenuItem> kv in widgetItems) kv.Value.Checked = cfg.GetB(kv.Key, "ativo", true);
            foreach (ToolStripMenuItem menu in new[] { scaleMenu, opacityMenu, fpsMenu })
            {
                float cur = cfg.GetF("geral", (string)menu.Tag, (string)menu.Tag == "fps" ? 30 : 1);
                foreach (ToolStripMenuItem it in menu.DropDownItems) it.Checked = Math.Abs((float)it.Tag - cur) < 0.001f;
            }
            statusItem.Text = StatusText();
        }

        internal string StatusText()
        {
            if (demoMode) return "Demonstração ativa";
            if (!reader.Connected && reader.WrongFormat) return "Jogo em Project CARS 1: mude para Project CARS 2";
            if (!reader.Connected) return "Aguardando o AMS2...";
            SharedMemory d = reader.Data;
            if (d.mVersion != 14 && d.mVersion != 0) return "Conectado (versão " + d.mVersion + " da memória)";
            if (!d.InGame) return "Conectado - no menu";
            return "Conectado: " + d.TrackName();
        }

        internal void SetLocked(bool v)
        {
            locked = v;
            foreach (OverlayWindow w in wins) w.Locked = v;
            if (v) foreach (OverlayWindow w in wins) { cfg.Set(w.P.Key, "x", w.Left); cfg.Set(w.P.Key, "y", w.ContentTop); }
            cfg.Set("geral", "travado", v);
            cfg.Save();
            Refresh();
        }

        internal void ReloadConfig()
        {
            cfg.Load();
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            foreach (OverlayWindow w in wins)
                w.PlaceContent(cfg.GetI(w.P.Key, "x", (int)(scr.Width * w.P.DefX)), cfg.GetI(w.P.Key, "y", (int)(scr.Height * w.P.DefY)));
            timer.Interval = Math.Max(10, 1000 / Math.Max(5, cfg.GetI("geral", "fps", 30)));
            Refresh();
        }

        void Tick(object sender, EventArgs e)
        {
            double now = sw.Elapsed.TotalSeconds, dt = now - last;
            last = now;
            if (showPanelEvent != null && showPanelEvent.WaitOne(0)) ShowPanel();
            if (Program.quitEvent != null && Program.quitEvent.WaitOne(0)) { Quit(); return; } // o outro canal abriu (um por vez)
            // demonstração da transmissão: câmera trocando de carro
            bool tvd = TvDemo;
            if (tvDemo && !tvd)
            {
                // desligaram a demo ou trocaram de modo por fora: some com o resultado que a demonstração tinha aberto
                tvDemo = false;
                cfg.Set("geral", "demo_tv", false); cfg.Save();
                tvDemoResPhase = false;
            }
            if (demo != null) demo.TvDemo = tvd;
            // desde a 2.6 a classificação fica na tela o tempo todo; a demonstração não a liga e desliga mais
            SharedMemory d;
            bool fresh;
            if (demoMode)
            {
                d = demo.Step(Math.Min(dt, 0.1));
                fresh = true;
                ctx.T = demoTracker;
                ctx.Connected = true;
            }
            else
            {
                reader.Read();
                fresh = reader.Fresh;
                d = reader.Data;
                ctx.T = tracker;
                ctx.Connected = reader.Live;
                if (ctx.Connected && d.InGame && now - lastRemember > 1) { lastRemember = now; RememberTrack(d); } // 1 vez por segundo basta
            }
            acc += dt;
            if (fresh) { ctx.T.Update(d, acc, true); acc = 0; }
            if (fresh && !demoMode && !Program.TestMode && cfg.GetB("analise", "gravar", true)) laps.Update(d, now); // v5.6
            // transmissão: modelo ao vivo ~10 vezes por segundo, se há gráfico de TV na tela ou página aberta no servidor
            string mode = Mode;
            bool serving = broadcast != null && broadcast.Running && !broadcast.AnalysisOnly;
            if ((serving || mode == "transmissao") && now - lastBroadcast >= 0.1)
            {
                lastBroadcast = now;
                try
                {
                    bool live = demoMode || (reader.Connected && d.InGame);
                    BModel model = live ? bstate.Update(d, ctx.T, cfg, now, demoMode) : bstate.OfflineModel(cfg);
                    ctx.B = model;
                    if (serving)
                    {
                        broadcast.SetState(BroadcastState.ToJson(model));
                        broadcast.SetMap(bstate.Map.Json);
                    }
                }
                catch { }
            }
            ctx.D = d; ctx.Time = now; ctx.Locked = locked; ctx.Demo = demoMode;
            if (migrateBase && d != null) MigrateBase();
            else if (migrateV2 && d != null) MigrateV2();

            bool active = demoMode || !cfg.GetB("geral", "ocultar_fora_do_foco", true) || GameInFront(); // v4.4: Alt+Tab esconde
            active = active && (demoMode || !cfg.GetB("geral", "ocultar_fora_da_pista", true) || (ctx.Connected && d.InGame && d.mGameState != SM.GAME_INGAME_PAUSED));
            bool forced = now < forceShowUntil; // logo depois do "restaurar": aparece mesmo fora da pista
            string sessKey = ctx.Connected ? SessionKey(d) : null;  // "aparece em" treino / classificação / corrida
            foreach (OverlayWindow w in wins)
            {
                if (fresh) w.P.Tick(ctx);
                bool on = !Program.TestMode && showAll && w.P.Group == mode && cfg.GetB(w.P.Key, "ativo", w.P.DefOn) && (active || !locked || forced) && (!locked || forced || w.P.HasContent(ctx))
                          && (sessKey == null || !locked || cfg.GetB(w.P.Key, sessKey, true));
                if (on && !w.Visible) w.Show();
                else if (!on && w.Visible) w.Hide();
                if (on && w.Due(ctx)) w.Render(ctx);
            }

            // aviso rápido: centralizado no alto da tela principal, só desenhado enquanto aparece
            if (now < toastUntil)
            {
                if (toastDirty || toastW.Due(ctx))
                {
                    bool keepLock = ctx.Locked;
                    ctx.Locked = true; // sem faixa de edição
                    Rectangle scr = Screen.PrimaryScreen.Bounds;
                    SizeF ts = toastP.Measure(ctx);
                    float tsc = toastW.Scale(ctx);
                    toastW.PlaceContent(scr.Left + (int)((scr.Width - ts.Width * tsc) / 2), scr.Top + (int)(scr.Height * 0.06f));
                    if (!toastW.Visible) { toastW.Show(); toastW.KeepOnTop(); }
                    toastW.Render(ctx);
                    ctx.Locked = keepLock;
                    toastDirty = false;
                }
            }
            else if (toastW.Visible) toastW.Hide();

            // Reafirma "sempre no topo" só quando a janela em primeiro plano muda (ex.: o jogo volta ao foco)
            // e, por garantia, a cada 15 s; antes era a cada 2 s em todas as janelas.
            IntPtr fg = GetForegroundWindow();
            UpdateGameKeys(fg);
            if (fg != lastForeground || now - lastTop > 15)
            {
                lastForeground = fg; lastTop = now;
                foreach (OverlayWindow w in wins) w.KeepOnTop();
            }

            if (now - lastSlow > 2)
            {
                // custo real do overlay nos últimos ~2 s (mostrado no painel)
                using (Process me = Process.GetCurrentProcess())
                {
                    double cpuMs = me.TotalProcessorTime.TotalMilliseconds;
                    int sent = 0;
                    foreach (OverlayWindow w in wins) sent += w.Sent;
                    if (lastSlow > 0)
                    {
                        double span = now - lastSlow;
                        CpuPercent = (cpuMs - lastCpuMs) / (span * 1000) * 100;
                        SentPerSec = (sent - lastSent) / span;
                    }
                    lastCpuMs = cpuMs; lastSent = sent;
                }
                lastSlow = now;
                if (!demoMode && reader.WrongFormat && !warnedFormat)
                {
                    warnedFormat = true;
                    tray.ShowBalloonTip(10000, "AMS2 Overlay",
                        "O AMS2 esta publicando a memoria no formato Project CARS 1. No jogo: Opcoes > Sistema > Memoria compartilhada = Project CARS 2.", ToolTipIcon.Warning);
                }
                string st = StatusText();
                statusItem.Text = st;
                tray.Text = ("AMS2 Overlay - " + st).Length > 63 ? ("AMS2 Overlay - " + st).Substring(0, 63) : "AMS2 Overlay - " + st;
            }
        }

        internal void Quit()
        {
            if (panel != null && !panel.IsDisposed) { panel.AllowClose = true; panel.Close(); }
            timer.Stop();
            foreach (OverlayWindow w in wins) { cfg.Set(w.P.Key, "x", w.Left); cfg.Set(w.P.Key, "y", w.ContentTop); w.Close(); }
            if (toastW != null) toastW.Close();
            cfg.Save();
            tray.Visible = false;
            tray.Dispose();
            poller.Dispose();
            hk.Dispose();
            if (broadcast != null) broadcast.Dispose();
            laps.Flush();
            reader.Dispose();
            ExitThread();
        }
    }
}
