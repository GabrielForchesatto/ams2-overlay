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
        AnalysisServer analysis;          // página da Análise de voltas; só existe depois que ela é aberta
        TrackMap trackMap;                // aprende o traçado para a prévia do painel (DemoTrack)
        double lastMap;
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
        ToolStripMenuItem statusItem, lockItem, showItem, hideItem, startupItem, panelItem;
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

            trackMap = new TrackMap(Path.Combine(baseDir, "mapas"));
            // v7.0: o overlay ficou só com os widgets do piloto. O que era da transmissão sai do overlay.ini, com cópia antes.
            if (!firstRun && BroadcastCleanup.Needed(cfg))
            {
                try { File.Copy(ini, ini + ".antes-7.0", false); } catch { }
                BroadcastCleanup.Run(cfg);
            }
            // escala pelo monitor (v1.14): numa instalação antiga, os widgets crescem mantendo a borda mais próxima
            if (!cfg.Has("geral", "escala_base")) { cfg.Set("geral", "escala_base", "auto"); migrateBase = !firstRun; }
            // visual 2.0: guarda uma cópia do overlay.ini antigo e reacomoda o layout uma vez
            if (!cfg.Has("geral", "visual"))
            {
                if (!firstRun) { migrateV2 = true; try { File.Copy(ini, ini + ".antes-2.0", false); } catch { } }
                cfg.Set("geral", "visual", 2);
            }
            locked = !firstRun && cfg.GetB("geral", "travado", true);
            // v4.3: a demonstração saiu do que o usuário vê; só os testes (TestMode) ainda a usam. Quem estava com ela ligada no
            // overlay.ini volta aos dados do jogo, uma vez só (marca migr_sem_demo), com cópia do ini antes.
            if (!Program.TestMode && !cfg.Has("geral", "migr_sem_demo"))
            {
                if (!firstRun && cfg.GetB("geral", "demo", false)) { try { File.Copy(ini, ini + ".antes-4.3", false); } catch { } }
                cfg.Set("geral", "demo", false);
                cfg.Set("geral", "migr_sem_demo", 1);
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
            cfg.GetB("analise", "gravar", true);
            cfg.GetI("analise", "porta", 8790);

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
            // traçado da pista para a prévia do painel: aprendido pelas posições dos carros, 10 vezes por segundo
            if (!demoMode && reader.Connected && d.InGame && now - lastMap >= 0.1) { lastMap = now; try { trackMap.Update(d, now); } catch { } }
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
                bool on = !Program.TestMode && showAll && cfg.GetB(w.P.Key, "ativo", w.P.DefOn) && (active || !locked || forced) && (!locked || forced || w.P.HasContent(ctx))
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
            if (analysis != null) analysis.Dispose();
            laps.Flush();
            reader.Dispose();
            ExitThread();
        }
    }
}
