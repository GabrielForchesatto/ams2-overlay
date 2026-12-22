using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>
    /// Medição de custo: desenha cada widget várias vezes com a corrida de demonstração e cronometra
    /// o desenho e a entrega da imagem. Compara o caminho antigo (v1.3) com o otimizado no mesmo processo.
    /// Uso: AMS2Overlay.exe --bench arquivo.txt
    /// </summary>
    static class Bench
    {
        public static void Run(string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("AMS2 Overlay " + Program.Version + " - custo por widget (corrida de demonstracao, escala 100%)");
            sb.AppendLine("CPU = % de UM nucleo gasto pelo widget na taxa de atualizacao dele. 'iguais' = quadros identicos ao anterior (nao vao para a tela).");
            double before = Pass(sb, "ANTES (v1.3: bitmap novo + copia a cada quadro, texto redesenhado)", true);
            double after = Pass(sb, "DEPOIS (superficie reaproveitada + cache de texto e formas + quadros iguais nao enviados)", false);
            sb.AppendLine();
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "RESUMO: {0:0.0}% -> {1:0.0}% de um nucleo ({2:0}% menos)", before, after, before > 0 ? (1 - after / before) * 100 : 0));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        static double Pass(StringBuilder sb, string title, bool legacy)
        {
            FrameSurface.Legacy = legacy;
            Theme.UseCache = !legacy;
            model = new BroadcastState(Path.GetTempPath());
            Config cfg = new Config(Path.Combine(Path.GetTempPath(), "ams2overlay-bench-" + Guid.NewGuid().ToString("N") + ".ini"));
            DemoSource demo = new DemoSource();
            Tracker tr = new Tracker(null);
            List<Painter> ps = Program.AllPainters();
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0;
            for (int k = 0; k < 30 * 120; k++) Step(c, demo, tr, ps, dt); // 2 min de corrida: widgets com histórico

            int fps = cfg.GetI("geral", "fps", 30);
            sb.AppendLine();
            sb.AppendLine(title);
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-14} {1,9} {2,9} {3,5} {4,9} {5,7}", "widget", "desenho", "entrega", "Hz", "CPU", "iguais"));
            double total = 0;
            int gc0 = GC.CollectionCount(0);
            Stopwatch all = Stopwatch.StartNew();
            foreach (Painter p in ps)
            {
                // taxa de cada widget: na v1.3 o delta rodava a cada quadro (30 Hz)
                double hz = p.Hz > 0 ? Math.Min(p.Hz, fps) : fps;
                if (legacy && p.Key == "delta") hz = fps;
                int stride = Math.Max(1, (int)Math.Round(fps / hz)); // avança a corrida entre quadros como no uso real
                using (FrameSurface surf = new FrameSurface())
                {
                    for (int i = 0; i < 20; i++) { Step(c, demo, tr, ps, dt); surf.Render(p, c, 1f); } // aquece caches
                    const int N = 240;
                    long draw = 0, present = 0; int same = 0;
                    for (int i = 0; i < N; i++)
                    {
                        for (int k = 0; k < stride; k++) Step(c, demo, tr, ps, dt);
                        long t0 = Stopwatch.GetTimestamp();
                        bool changed = surf.Render(p, c, 1f);
                        long t1 = Stopwatch.GetTimestamp();
                        if (changed) surf.SimulatePresent(); else same++;
                        long t2 = Stopwatch.GetTimestamp();
                        draw += t1 - t0; present += t2 - t1;
                    }
                    double msD = draw * 1000.0 / Stopwatch.Frequency / N, msP = present * 1000.0 / Stopwatch.Frequency / N;
                    double cpu = (msD + msP) * hz / 10.0;
                    total += cpu;
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-14} {1,7:0.00}ms {2,7:0.00}ms {3,5:0} {4,8:0.0}% {5,6}%", p.Key, msD, msP, hz, cpu, same * 100 / N));
                }
            }
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  TOTAL: {0:0.0}% de um nucleo com todos os widgets visiveis | coletas de lixo: {1} em {2:0.0} s",
                total, GC.CollectionCount(0) - gc0, all.Elapsed.TotalSeconds));
            return total;
        }

        /// <summary>
        /// Teste com janelas reais em camadas, criadas fora de todos os monitores (nada aparece na tela):
        /// confere se o envio à tela funciona e mede o custo completo por quadro, incluindo o UpdateLayeredWindow.
        /// </summary>
        public static void RunWindows(string path)
        {
            FrameSurface.Legacy = false;
            Theme.UseCache = true;
            model = new BroadcastState(Path.GetTempPath());
            Config cfg = new Config(Path.Combine(Path.GetTempPath(), "ams2overlay-bench-" + Guid.NewGuid().ToString("N") + ".ini"));
            DemoSource demo = new DemoSource();
            Tracker tr = new Tracker(null);
            List<Painter> ps = Program.AllPainters();
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0;
            for (int k = 0; k < 30 * 120; k++) Step(c, demo, tr, ps, dt);
            int fps = cfg.GetI("geral", "fps", 30);
            Rectangle vs = System.Windows.Forms.SystemInformation.VirtualScreen;
            Point off = new Point(vs.Left - 6000, vs.Top - 6000);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("AMS2 Overlay " + Program.Version + " - janelas reais fora da tela (" + off.X + "," + off.Y + "), quadro completo com envio a tela");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-14} {1,9} {2,5} {3,9} {4,8} {5,7}", "widget", "quadro", "Hz", "CPU", "enviados", "falhas"));
            double total = 0; int fails = 0;
            foreach (Painter p in ps)
            {
                double hz = p.Hz > 0 ? Math.Min(p.Hz, fps) : fps;
                int stride = Math.Max(1, (int)Math.Round(fps / hz));
                OverlayWindow w = new OverlayWindow(p, cfg);
                w.Locked = true;
                w.Location = off;
                w.Show();
                System.Windows.Forms.Application.DoEvents();
                for (int i = 0; i < 20; i++) { Step(c, demo, tr, ps, dt); w.Render(c); }
                int sent0 = w.Sent;
                const int N = 240;
                long ticks = 0;
                for (int i = 0; i < N; i++)
                {
                    for (int k = 0; k < stride; k++) Step(c, demo, tr, ps, dt);
                    long t0 = Stopwatch.GetTimestamp();
                    w.Render(c);
                    ticks += Stopwatch.GetTimestamp() - t0;
                    if (i % 30 == 0) System.Windows.Forms.Application.DoEvents();
                }
                double ms = ticks * 1000.0 / Stopwatch.Frequency / N;
                double cpu = ms * hz / 10.0;
                total += cpu; fails += w.Failed;
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-14} {1,7:0.00}ms {2,5:0} {3,8:0.0}% {4,7}% {5,7}", p.Key, ms, hz, cpu, (w.Sent - sent0) * 100 / N, w.Failed));
                w.Close();
                w.Dispose();
            }
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  TOTAL: {0:0.0}% de um nucleo | falhas de envio: {1}", total, fails));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>
        /// Teste da transmissão sem janelas: corrida de demonstração + servidor local por alguns segundos.
        /// Uso: --transmissao-teste pasta_base porta segundos [resultado]
        /// </summary>
        public static void RunBroadcastTest(string baseDir, int port, int seconds, bool results)
        {
            Config cfg = new Config(Path.Combine(Path.GetTempPath(), "ams2overlay-bench-" + Guid.NewGuid().ToString("N") + ".ini"));
            DemoSource demo = new DemoSource();
            Tracker tr = new Tracker(null);
            BroadcastState st = new BroadcastState(baseDir) { };
            BroadcastServer srv = new BroadcastServer(Path.Combine(baseDir, "transmissao"), port);
            srv.Start();
            if (!srv.Running) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "ams2overlay-transmissao-erro.txt"), srv.Error ?? "?"); return; }
            double dt = 1 / 30.0, t = 0;
            SharedMemory d = null;
            for (int k = 0; k < 30 * 150; k++) // 2,5 min de corrida, rápido
            {
                d = demo.Step(dt); t += dt; tr.Update(d, dt, true);
                if (k % 3 == 0) { st.Update(d, tr, cfg, t, true); }
            }
            st.ShowResults = results;
            Stopwatch sw = Stopwatch.StartNew();
            double last = 0;
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                d = demo.Step(dt); t += dt; tr.Update(d, dt, true);
                if (sw.Elapsed.TotalSeconds - last >= 0.1)
                {
                    last = sw.Elapsed.TotalSeconds;
                    srv.SetState(BroadcastState.ToJson(st.Update(d, tr, cfg, t, true)));
                    srv.SetMap(st.Map.Json);
                }
                System.Threading.Thread.Sleep(33);
            }
            srv.Dispose();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] state);

        /// <summary>
        /// Teste das teclas de atalho: leitura/escrita do overlay.ini e gravação pela caixa, com teclas simuladas
        /// enviadas só para uma janela invisível deste teste (não mexe no teclado nem em outros programas).
        /// Uso: --atalhos-teste arquivo.txt
        /// </summary>
        public static void HotkeysTest(string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("1) Leitura do overlay.ini");
            foreach (string s in new[] { "8", "9", "Ctrl+9", "Ctrl + 9", "Num 9", "NumPad9", "Shift+F5", "Alt+Oem1", "Ctrl+Alt+L", "F12", "Num +", "Ctrl+Num +", "Back", "Nenhum", "Ctrl+", "Banana" })
            {
                uint m; System.Windows.Forms.Keys k;
                bool ok = Hotkeys.Parse(s, out m, out k);
                sb.AppendLine(string.Format("  {0,-14} -> {1}", "\"" + s + "\"", ok ? Hotkeys.Format(m, k) + "  |  mostra: " + Hotkeys.Display(Hotkeys.Format(m, k)) + "  |  " +
                    (Hotkeys.IsGlobal(m) ? "vale em qualquer programa" : "so com o AMS2 na frente") : "(invalido)"));
            }
            sb.AppendLine();
            sb.AppendLine("2) Gravacao pela caixa (teclas simuladas so na janela de teste)");
            using (System.Windows.Forms.Form f = new System.Windows.Forms.Form { ShowInTaskbar = false, StartPosition = System.Windows.Forms.FormStartPosition.Manual,
                                                                                  Location = new Point(-6000, -6000), Size = new Size(320, 80), FormBorderStyle = System.Windows.Forms.FormBorderStyle.None })
            {
                HotkeyBox box = new HotkeyBox { Location = new Point(10, 10), Size = new Size(200, 30) };
                f.Controls.Add(box);
                IntPtr fh = f.Handle, bh = box.Handle;
                string got = null; bool cancel = false;
                box.Recorded += v => got = v;
                box.Cancelled += () => cancel = true;
                var K = typeof(System.Windows.Forms.Keys);
                object[][] cases = {
                    new object[] { "8", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.D8 },
                    new object[] { "9", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.D9 },
                    new object[] { "Num 9", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.NumPad9 },
                    new object[] { "F5", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.F5 },
                    new object[] { "Ctrl + 9", new[] { System.Windows.Forms.Keys.ControlKey }, System.Windows.Forms.Keys.D9 },
                    new object[] { "Alt + 8", new[] { System.Windows.Forms.Keys.Menu }, System.Windows.Forms.Keys.D8 },
                    new object[] { "Shift + F5", new[] { System.Windows.Forms.Keys.ShiftKey }, System.Windows.Forms.Keys.F5 },
                    new object[] { "Ctrl + Alt + L", new[] { System.Windows.Forms.Keys.ControlKey, System.Windows.Forms.Keys.Menu }, System.Windows.Forms.Keys.L },
                    new object[] { "Backspace", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.Back },
                    new object[] { "Tab", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.Tab },
                    new object[] { "Enter", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.Return },
                    new object[] { "Esc", new System.Windows.Forms.Keys[0], System.Windows.Forms.Keys.Escape },
                };
                foreach (object[] c in cases)
                {
                    got = null; cancel = false;
                    box.Value = Hotkeys.None;
                    box.Start();
                    System.Windows.Forms.Keys[] mods = (System.Windows.Forms.Keys[])c[1];
                    byte[] st = new byte[256];
                    bool alt = false;
                    foreach (System.Windows.Forms.Keys mk in mods)
                    {
                        // aperta o modificador (estado do teclado deste processo + mensagem), como numa digitação real
                        st[(int)mk] = 0x80;
                        if (mk == System.Windows.Forms.Keys.Menu) { alt = true; st[(int)System.Windows.Forms.Keys.LMenu] = 0x80; }
                        if (mk == System.Windows.Forms.Keys.ControlKey) st[(int)System.Windows.Forms.Keys.LControlKey] = 0x80;
                        if (mk == System.Windows.Forms.Keys.ShiftKey) st[(int)System.Windows.Forms.Keys.LShiftKey] = 0x80;
                        SetKeyboardState(st);
                        PostMessage(bh, alt ? 0x104 : 0x100, (IntPtr)(int)mk, (IntPtr)(alt ? (1 << 29) | 1 : 1));
                        for (int i = 0; i < 3; i++) System.Windows.Forms.Application.DoEvents();
                    }
                    SetKeyboardState(st);
                    PostMessage(bh, alt ? 0x104 : 0x100, (IntPtr)(int)(System.Windows.Forms.Keys)c[2], (IntPtr)(alt ? (1 << 29) | 1 : 1));
                    for (int i = 0; i < 5; i++) System.Windows.Forms.Application.DoEvents();
                    SetKeyboardState(new byte[256]);
                    string res = got != null ? Hotkeys.Display(got) + "   (guardado: " + got + ")" : (cancel ? "(cancelado)" : "(nada gravado)");
                    sb.AppendLine(string.Format("  aperta {0,-16} -> {1}", (string)c[0], res));
                    if (box.Capturing) box.Cancel();
                }
            }

            sb.AppendLine();
            sb.AppendLine("3) Leitura direta do teclado com o AMS2 na frente (teclado simulado: nao toca no teclado real)");
            HashSet<int> down = new HashSet<int>();
            List<int> fired = new List<int>();
            KeyPoller kp = new KeyPoller(IntPtr.Zero, false);
            kp.IsDown = vk => down.Contains(vk);
            kp.Fire = id => fired.Add(id);
            kp.SetBinds(new[] {
                new KeyPoller.Bind { Id = 1, Mods = Hotkeys.MOD_CONTROL, Key = System.Windows.Forms.Keys.D1 },
                new KeyPoller.Bind { Id = 2, Mods = 0, Key = System.Windows.Forms.Keys.D8 },
                new KeyPoller.Bind { Id = 6, Mods = Hotkeys.MOD_CONTROL | Hotkeys.MOD_ALT, Key = System.Windows.Forms.Keys.T } });
            Dictionary<int, string> names = new Dictionary<int, string> { { 1, "travar (Ctrl+1)" }, { 2, "mostrar (8)" }, { 6, "modo (Ctrl+Alt+T)" } };
            int okCount = 0, total = 0;
            // estado do teclado, se o jogo esta na frente, o que deve disparar
            object[][] seq = {
                new object[] { "Ctrl+1 com o jogo fora da frente", new[] { 0x11, 0x31 }, false, "" },
                new object[] { "jogo vem pra frente com Ctrl+1 ja apertado", new[] { 0x11, 0x31 }, true, "" },
                new object[] { "solta tudo", new int[0], true, "" },
                new object[] { "aperta Ctrl", new[] { 0x11 }, true, "" },
                new object[] { "aperta 1 com Ctrl", new[] { 0x11, 0x31 }, true, "travar (Ctrl+1)" },
                new object[] { "segura Ctrl+1", new[] { 0x11, 0x31 }, true, "" },
                new object[] { "solta o 1", new[] { 0x11 }, true, "" },
                new object[] { "aperta 1 de novo", new[] { 0x11, 0x31 }, true, "travar (Ctrl+1)" },
                new object[] { "solta tudo", new int[0], true, "" },
                new object[] { "aperta 8", new[] { 0x38 }, true, "mostrar (8)" },
                new object[] { "solta tudo", new int[0], true, "" },
                new object[] { "Shift+8 (modificador a mais)", new[] { 0x10, 0x38 }, true, "" },
                new object[] { "solta tudo", new int[0], true, "" },
                new object[] { "Ctrl+Shift+1 (modificador a mais)", new[] { 0x11, 0x10, 0x31 }, true, "" },
                new object[] { "solta tudo", new int[0], true, "" },
                new object[] { "Ctrl+Alt+T", new[] { 0x11, 0x12, 0x54 }, true, "modo (Ctrl+Alt+T)" },
                new object[] { "solta tudo", new int[0], true, "" },
                new object[] { "jogo sai da frente e aperta 8", new[] { 0x38 }, false, "" },
                new object[] { "jogo volta com o 8 apertado", new[] { 0x38 }, true, "" },
                new object[] { "solta tudo", new int[0], true, "" },
                new object[] { "aperta 8", new[] { 0x38 }, true, "mostrar (8)" },
            };
            foreach (object[] c in seq)
            {
                down.Clear(); foreach (int vk in (int[])c[1]) down.Add(vk);
                fired.Clear();
                kp.Active = (bool)c[2];
                kp.Step();
                List<string> got = new List<string>();
                foreach (int id in fired) got.Add(names[id]);
                string g = string.Join(", ", got.ToArray()), want = (string)c[3];
                bool ok = g == want; total++; if (ok) okCount++;
                sb.AppendLine(string.Format("  {0,-46} -> {1,-20} {2}", (string)c[0], g.Length == 0 ? "nada" : g, ok ? "OK" : "ERRO (esperado: " + (want.Length == 0 ? "nada" : want) + ")"));
            }
            sb.AppendLine("  " + okCount + " de " + total + " certos");

            sb.AppendLine();
            sb.AppendLine("4) Mesmo aperto pelos dois caminhos (registro do Windows e leitura direta): vale um so");
            HotkeyDedupe dd = new HotkeyDedupe();
            object[][] dup = {
                new object[] { 1, false, 1000, true, "registro chega" },
                new object[] { 1, true, 1012, false, "leitura direta do mesmo aperto, 12 ms depois" },
                new object[] { 1, false, 1400, true, "segundo aperto rapido (400 ms), pelo registro" },
                new object[] { 1, true, 1415, false, "leitura direta do segundo aperto" },
                new object[] { 2, true, 5000, true, "jogo bloqueou o registro: so a leitura direta" },
                new object[] { 2, true, 5200, true, "outro aperto 200 ms depois, mesma origem" },
                new object[] { 3, true, 9000, true, "leitura direta chega primeiro" },
                new object[] { 3, false, 8995, false, "registro do mesmo aperto, processado depois" },
                new object[] { 4, false, int.MaxValue - 5, true, "registro perto da virada do relogio" },
                new object[] { 4, true, int.MinValue + 5, false, "leitura direta depois da virada" },
            };
            int okd = 0;
            foreach (object[] c in dup)
            {
                bool acc = dd.Accept((int)c[0], (bool)c[1], (int)c[2]);
                bool ok = acc == (bool)c[3]; if (ok) okd++;
                sb.AppendLine(string.Format("  {0,-48} -> {1,-9} {2}", (string)c[4], acc ? "executa" : "ignora", ok ? "OK" : "ERRO"));
            }
            sb.AppendLine("  " + okd + " de " + dup.Length + " certos");

            sb.AppendLine();
            sb.AppendLine("5) Caminho completo: thread de leitura -> aviso -> janela de atalhos (teclado simulado)");
            using (HotkeyWindow hw = new HotkeyWindow())
            {
                List<string> got = new List<string>();
                hw.Pressed += (id, polled, time) => got.Add(id + "|" + polled + "|" + Math.Abs(unchecked(Environment.TickCount - time)));
                int[][] state = { new int[0] };
                KeyPoller live = new KeyPoller(hw.Handle, true);
                live.IsDown = vk => Array.IndexOf(state[0], vk) >= 0;
                live.SetBinds(new[] { new KeyPoller.Bind { Id = 1, Mods = Hotkeys.MOD_CONTROL, Key = System.Windows.Forms.Keys.D1 } });
                Action<int> pump = ms => { Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { System.Windows.Forms.Application.DoEvents(); System.Threading.Thread.Sleep(2); } };
                live.Active = true; pump(80);
                state[0] = new[] { 0x11, 0x31 }; pump(120);
                state[0] = new int[0]; pump(80);
                string a = got.Count == 1 && got[0].StartsWith("1|True|") ? "OK" : "ERRO";
                sb.AppendLine("  Ctrl+1 com o jogo na frente: " + got.Count + " aviso(s) " + (got.Count > 0 ? "(id|leitura direta|atraso ms = " + got[0] + ")" : "") + "  " + a);
                got.Clear();
                live.Active = false; pump(30);
                state[0] = new[] { 0x11, 0x31 }; pump(120);
                state[0] = new int[0]; pump(50);
                sb.AppendLine("  Ctrl+1 com o jogo fora da frente: " + got.Count + " aviso(s)  " + (got.Count == 0 ? "OK" : "ERRO"));
                live.Dispose();
            }

            sb.AppendLine();
            sb.AppendLine("6) Restaurar: widget fora de todas as telas volta para a posicao padrao");
            Rectangle[] scr = { new Rectangle(0, 0, 2560, 1440), new Rectangle(-1920, 0, 1920, 1080) };
            object[][] rects = {
                new object[] { "dentro do monitor principal", new Rectangle(100, 100, 300, 200), true },
                new object[] { "no monitor da esquerda", new Rectangle(-1000, 100, 300, 200), true },
                new object[] { "60 px aparecendo na borda", new Rectangle(2500, 100, 300, 200), true },
                new object[] { "so 20 px aparecendo na borda", new Rectangle(2540, 100, 300, 200), false },
                new object[] { "num monitor que nao existe mais", new Rectangle(3000, 100, 300, 200), false },
                new object[] { "acima da tela", new Rectangle(500, -600, 300, 200), false },
                new object[] { "abaixo do monitor da esquerda", new Rectangle(-1000, 1200, 300, 200), false },
            };
            int okr = 0;
            foreach (object[] c in rects)
            {
                bool on = App.OnAnyScreen((Rectangle)c[1], scr);
                bool ok = on == (bool)c[2]; if (ok) okr++;
                sb.AppendLine(string.Format("  {0,-34} -> {1,-24} {2}", (string)c[0], on ? "fica onde esta" : "volta para a posicao padrao", ok ? "OK" : "ERRO"));
            }
            sb.AppendLine("  " + okr + " de " + rects.Length + " certos");
            uint rm; System.Windows.Forms.Keys rk;
            bool parsed = Hotkeys.Parse(Hotkeys.All[Hotkeys.All.Length - 1].Default, out rm, out rk);
            sb.AppendLine("  atalho padrao do restaurar: " + Hotkeys.Display(Hotkeys.All[Hotkeys.All.Length - 1].Default) + (parsed ? "  OK" : "  ERRO"));

            sb.AppendLine();
            sb.AppendLine("7) Custo da leitura direta (teclado real, so leitura, 3 s ligada)");
            using (Process me = Process.GetCurrentProcess())
            {
                int presses = 0;
                KeyPoller real = new KeyPoller(IntPtr.Zero, true);
                real.Fire = id => presses++;
                real.SetBinds(new[] { new KeyPoller.Bind { Id = 1, Mods = Hotkeys.MOD_CONTROL, Key = System.Windows.Forms.Keys.D1 },
                                      new KeyPoller.Bind { Id = 2, Mods = Hotkeys.MOD_CONTROL | Hotkeys.MOD_ALT, Key = System.Windows.Forms.Keys.O } });
                System.Threading.Thread.Sleep(200);
                me.Refresh();
                double cpu0 = me.TotalProcessorTime.TotalMilliseconds;
                Stopwatch w = Stopwatch.StartNew();
                real.Active = true;
                System.Threading.Thread.Sleep(3000);
                real.Active = false;
                me.Refresh();
                double cpu = me.TotalProcessorTime.TotalMilliseconds - cpu0;
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  CPU usada: {0:0.0} ms em {1:0.0} s = {2:0.000}% de um nucleo", cpu, w.Elapsed.TotalSeconds, cpu / w.Elapsed.TotalMilliseconds * 100));
                real.Dispose();
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>
        /// Demonstração da transmissão sem abrir janelas: corrida falsa com a câmera trocando de carro e o resultado
        /// a cada minuto (mesma regra do overlay), com capturas da tela de TV em momentos escolhidos.
        /// Uso: --demo-tv-teste pasta
        /// </summary>
        public static void TvDemoTest(string dir)
        {
            Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder();
            Config cfg = new Config(Path.Combine(dir, "nao-existe.ini"));
            DemoSource demo = new DemoSource();
            demo.StartTv(); // como o botão do painel: corrida já depois da 1ª volta
            Tracker tr = new Tracker(null);
            BroadcastState bs = new BroadcastState(dir);
            List<Painter> ps = Program.AllPainters().FindAll(p => p.Group == "transmissao");
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0;
            int lastFocus = -2; bool lastRes = false; string lastFlag = null;
            int events = 0; HashSet<long> seen = new HashSet<long>();
            double[] shots = { 8, 28, 45, 90, 140 };
            int shot = 0;
            for (int k = 0; k < 30 * 150; k++)
            {
                c.D = demo.Step(dt);
                t += dt; c.Time = t;
                tr.Update(c.D, dt, true);
                double ct = t % 60; bool res = ct >= 40 && ct < 52;
                if (res != lastRes) { lastRes = res; bs.ShowResults = res; sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,5:0.0} s  resultado {1}", t, res ? "aparece" : "some")); }
                if (k % 3 == 0) c.B = bs.Update(c.D, tr, cfg, t, true);
                foreach (Painter p in ps) p.Tick(c);
                if (c.B == null) continue;
                if (c.B.Foco != lastFocus)
                {
                    lastFocus = c.B.Foco;
                    BCar car = c.B.Car(lastFocus);
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,5:0.0} s  camera em {1}", t, car != null ? car.Nome + " (P" + car.Pos + ")" : "?"));
                }
                if (c.B.Bandeira != lastFlag) { lastFlag = c.B.Bandeira; sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,5:0.0} s  bandeira {1}", t, lastFlag)); }
                foreach (BEvent e in c.B.Eventos) if (seen.Add(e.Id)) { events++; sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,5:0.0} s  evento: {1} - {2}", t, e.Titulo, e.Texto)); }
                if (shot < shots.Length && t >= shots[shot])
                {
                    TvScreen(ps, c, Path.Combine(dir, "tv_" + (int)shots[shot] + "s.png"));
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,5:0.0} s  captura tv_{1}s.png", t, (int)shots[shot]));
                    shot++;
                }
            }
            sb.AppendLine("eventos: " + events);

            // overlay reiniciado no meio da demonstração: o overlay.ini marcado volta ao que era antes dela
            string ini = Path.Combine(dir, "reinicio-teste.ini");
            if (File.Exists(ini)) File.Delete(ini);
            Config ci = new Config(ini);
            ci.Set("geral", "modo", "transmissao"); ci.Set("geral", "demo", true);
            ci.Set("geral", "demo_tv", true); ci.Set("geral", "demo_tv_modo", "piloto"); ci.Set("geral", "demo_tv_demo", false);
            ci.Save();
            bool undone = App.RecoverFromTvDemo(new Config(ini)); // como no próximo início
            Config ck = new Config(ini);                          // o que ficou gravado
            bool okA = undone && ck.Get("geral", "modo", "?") == "piloto" && !ck.GetB("geral", "demo", true) && !ck.GetB("geral", "demo_tv", true);
            sb.AppendLine("reinicio no meio da demonstracao: desfez=" + undone + " modo=" + ck.Get("geral", "modo", "?") + " demo=" + ck.GetB("geral", "demo", true) +
                          " marca=" + ck.GetB("geral", "demo_tv", true) + (okA ? "  OK" : "  ERRO"));
            // sem a marca (demonstração de pilotagem ligada de propósito): não mexe
            Config cl = new Config(ini); cl.Set("geral", "demo", true); cl.Set("geral", "modo", "piloto"); cl.Save();
            bool touched = App.RecoverFromTvDemo(new Config(ini));
            bool okB = !touched && new Config(ini).GetB("geral", "demo", false);
            sb.AppendLine("demonstracao de pilotagem ligada de proposito: mexeu=" + touched + (okB ? "  OK" : "  ERRO"));
            File.WriteAllText(Path.Combine(dir, "demo-tv.txt"), sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>
        /// Demonstração numa pista real: lê o mapa aprendido em pasta\mapas, roda a demonstração da transmissão nele e
        /// confere se o mapa da TV é o da pista e se os carros andam em cima do traçado.
        /// Uso: --demo-pista-teste pasta local variacao comprimento
        /// </summary>
        public static void TrackDemoTest(string dir, string loc, string vari, float len, float targetLap)
        {
            StringBuilder sb = new StringBuilder();
            DemoTrack physics = DemoTrack.Load(Path.Combine(dir, "mapas"), loc, vari, len);
            DemoTrack track = DemoTrack.Load(Path.Combine(dir, "mapas"), loc, vari, len, targetLap);
            sb.AppendLine("pista: " + loc + " / " + vari + " / " + len.ToString("0.0", CultureInfo.InvariantCulture) + " m -> mapa " + (track != null ? "carregado" : "NAO ENCONTRADO"));
            if (track != null)
            {
                double vmin = 999, vmax = 0, step = len / 600.0;
                for (int i = 0; i < 600; i++) { double v = track.Speed((i + 0.5) * step); vmin = Math.Min(vmin, v); vmax = Math.Max(vmax, v); }
                sb.AppendLine("volta so pela fisica: " + Theme.LapTime((float)physics.LapTime));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "no ritmo da categoria ({0}): volta {1}, de {2:0} a {3:0} km/h",
                    targetLap > 0 ? Theme.LapTime(targetLap) : "sem tempo guardado", Theme.LapTime((float)track.LapTime), vmin * 3.6, vmax * 3.6));
            }
            Config cfg = new Config(Path.Combine(dir, "nao-existe.ini"));
            DemoSource demo = new DemoSource(track);
            demo.StartTv();
            Tracker tr = new Tracker(null);
            BroadcastState bs = new BroadcastState(dir);
            List<Painter> ps = Program.AllPainters().FindAll(p => p.Group == "transmissao");
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0, firstComplete = -1;
            int onMap = 0, samples = 0;
            for (int k = 0; k < 30 * 20; k++)
            {
                c.D = demo.Step(dt); t += dt; c.Time = t;
                tr.Update(c.D, dt, true);
                if (k % 3 == 0) c.B = bs.Update(c.D, tr, cfg, t, true);
                foreach (Painter p in ps) p.Tick(c);
                if (firstComplete < 0 && c.B != null) firstComplete = bs.Map.Complete;
                if (c.B != null && k % 30 == 0) foreach (BCar car in c.B.Lista) { samples++; if (car.NoMapa) onMap++; }
            }
            sb.AppendLine("nome na barra da sessao: " + (c.B != null ? c.B.Pista : "?"));
            if (c.B != null)
            {
                List<string> laps = new List<string>();
                foreach (BCar car in c.B.Lista) if (laps.Count < 5 && !string.IsNullOrEmpty(car.Melhor) && car.Melhor != "-") laps.Add(car.Sigla + " " + car.Melhor);
                sb.AppendLine("melhores voltas na torre (5 primeiros com tempo): " + string.Join(", ", laps.ToArray()));
            }
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "mapa da TV: {0:0}% completo no 1o quadro (carregado do arquivo da pista), {1:0}% depois de 20 s", firstComplete * 100, bs.Map.Complete * 100));
            sb.AppendLine("carros desenhados no mapa: " + onMap + " de " + samples + " leituras");
            TvScreen(ps, c, Path.Combine(dir, "tv_pista_real.png"));
            foreach (Painter p in ps) if (p is TvMapPainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "tv_mapa_demo.png"), System.Drawing.Imaging.ImageFormat.Png);
            File.WriteAllText(Path.Combine(dir, "demo-pista.txt"), sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>
        /// Como o layout de um overlay.ini (cópia) fica depois da reacomodação do visual 2.0: uma imagem do modo piloto e
        /// outra do modo transmissão, no tamanho da tela principal. Uso: --layout-v2-teste copia.ini pasta
        /// </summary>
        public static void LayoutV2Test(string ini, string dir)
        {
            Directory.CreateDirectory(dir);
            Config cfg = new Config(ini);
            DemoSource demo = new DemoSource();
            demo.StartTv();
            Tracker tr = new Tracker(null);
            BroadcastState bs = new BroadcastState(dir);
            List<Painter> all = Program.AllPainters();
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            for (int k = 0; k < 30 * 100; k++)
            {
                c.D = demo.Step(1 / 30.0); c.Time += 1 / 30.0; tr.Update(c.D, 1 / 30.0, true);
                if (k % 3 == 0) c.B = bs.Update(c.D, tr, cfg, c.Time, true);
                foreach (Painter p in all) p.Tick(c);
            }
            Rectangle scr = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            StringBuilder log = new StringBuilder();
            foreach (string grp in new[] { "piloto", "transmissao" })
            {
                List<Painter> ps = all.FindAll(p => p.Group == grp && cfg.GetB(p.Key, "ativo", p.DefOn));
                List<Painter> mv = new List<Painter>(); List<RectangleF> old = new List<RectangleF>(); List<SizeF> now = new List<SizeF>();
                Dictionary<string, float> scale = new Dictionary<string, float>();
                Dictionary<string, Point> pos = new Dictionary<string, Point>();
                foreach (Painter p in ps)
                    using (OverlayWindow w = new OverlayWindow(p, cfg))
                    {
                        float sc = w.Scale(c); scale[p.Key] = sc;
                        int x = cfg.GetI(p.Key, "x", w.Left), y = cfg.GetI(p.Key, "y", w.Top);
                        pos[p.Key] = new Point(x, y);
                        SizeF o;
                        if (!App.OldSize.TryGetValue(p.Key, out o)) continue;
                        SizeF m = p.Measure(c);
                        mv.Add(p); old.Add(new RectangleF(x, y, o.Width * sc, o.Height * sc)); now.Add(new SizeF(m.Width * sc, m.Height * sc));
                    }
                Point[] np = App.ReflowV2(scr, mv.ConvertAll(p => p.Key).ToArray(), old.ToArray(), now.ToArray());
                for (int i = 0; i < mv.Count; i++)
                {
                    pos[mv[i].Key] = np[i];
                    log.AppendLine(string.Format("{0,-14} ({1},{2}) {3:0}x{4:0}  ->  ({5},{6}) {7:0}x{8:0}", mv[i].Key, (int)old[i].X, (int)old[i].Y, old[i].Width, old[i].Height, np[i].X, np[i].Y, now[i].Width, now[i].Height));
                }
                using (Bitmap img = new Bitmap(scr.Width, scr.Height))
                {
                    using (Graphics g = Graphics.FromImage(img))
                    {
                        g.Clear(Color.FromArgb(96, 104, 112));
                        foreach (Painter p in ps)
                            if (p.HasContent(c) && !(p is TvResultPainter))
                                using (Bitmap b = OverlayWindow.Draw(p, c, scale[p.Key])) g.DrawImage(b, pos[p.Key].X, pos[p.Key].Y, b.Width, b.Height);
                    }
                    img.Save(Path.Combine(dir, grp == "piloto" ? "tela_v2_piloto.png" : "tela_v2_tv.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            File.WriteAllText(Path.Combine(dir, "layout-v2.txt"), log.ToString(), new UTF8Encoding(false));
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);

        /// <summary>
        /// Teste do launcher sem aparecer na tela: sobe um overlay isolado numa pasta de teste (demonstração ligada, sem
        /// bandeja, sem atalhos, sem widgets na tela), mostra o painel escondido pelo DWM e salva cada página em PNG.
        /// Uso: --painel-teste pasta
        /// </summary>
        public static void PanelTest(string dir, float scale)
        {
            Lz.Forced = scale; // 0 = escala do monitor de verdade
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "overlay.ini"), "[geral]\r\ndemo=1\r\ntravado=1\r\nbarra_de_tarefas=0\r\nabrir_painel=0\r\n[transmissao]\r\nporta=8797\r\ntitulo=Copa Teste de Título\r\n[tv_sessao]\r\nmostrar_pista=0\r\n[atalhos]\r\ntravar=Ctrl+1\r\nmodo=Ctrl+5\r\n", new UTF8Encoding(false));
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            IntPtr fg0 = GetForegroundWindow();
            App app = new App(dir, null, true);
            PanelForm f = new PanelForm(app);
            f.TestShow();
            Action<int> pump = ms => { Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { System.Windows.Forms.Application.DoEvents(); System.Threading.Thread.Sleep(5); } };
            pump(1500);
            // widgets pela chave (o índice muda quando entra widget novo)
            List<Painter> order = Program.AllPainters();
            Func<string, int> W = key => order.FindIndex(p => p.Key == key);
            object[][] shots = { new object[] { "inicio", -1, "1_inicio" }, new object[] { "widgets", W("relativo"), "2_widgets_relativo" }, new object[] { "widgets", W("pneus"), "3_widgets_pneus" },
                                 new object[] { "widgets", W("tv_torre"), "4_widgets_torre" }, new object[] { "widgets", W("bandeira"), "w_bandeira" }, new object[] { "widgets", W("carro"), "w_carro" }, new object[] { "widgets", W("tv_batalha"), "w_batalha" }, new object[] { "widgets", W("tv_eventos"), "w_eventos" }, new object[] { "widgets", W("punicoes"), "w_punicoes" }, new object[] { "widgets", W("tv_punicoes"), "w_tv_punicoes" }, new object[] { "widgets", W("pedais"), "w_pedais" }, new object[] { "widgets", W("paginas"), "w_paginas" }, new object[] { "widgets", W("tv_sessao"), "w_tv_sessao_titulo_sem_pista" }, new object[] { "layout", -1, "5_layout" }, new object[] { "atalhos", -1, "6_atalhos" },
                                 new object[] { "transmissao", -1, "7_transmissao" }, new object[] { "geral", -1, "8_geral" } };
            foreach (object[] s in shots)
            {
                f.TestPage((string)s[0], (int)s[1]);
                pump(800);
                using (Bitmap b = new Bitmap(f.Width, f.Height))
                {
                    using (Graphics g = Graphics.FromImage(b)) { IntPtr hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
                    b.Save(Path.Combine(dir, (string)s[2] + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            // painel de páginas (v4.3): clicar no botão "Pneus" troca a página da prévia e a do widget
            {
                f.TestPage("widgets", W("paginas")); pump(500);
                bool clicked = f.TestClickPageTab("pneus"); pump(600);
                string pg = f.TestConfig.Get("paginas", "pagina", "?");
                using (Bitmap b = new Bitmap(f.Width, f.Height))
                {
                    using (Graphics g = Graphics.FromImage(b)) { IntPtr hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
                    b.Save(Path.Combine(dir, "w_paginas_pneus.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
                File.WriteAllText(Path.Combine(dir, "abas.txt"), (clicked && pg == "pneus" ? "OK" : "ERRO") + ": clique em Pneus -> pagina=" + pg);
            }
            // "Restaurar este widget" (v2.9): estraga o widget dos pedais e restaura
            {
                Config tc = f.TestConfig;
                tc.Set("pedais", "largura", 200); tc.Set("pedais", "escala", 1.6f); tc.Set("pedais", "volante", true); tc.Set("pedais", "sessao_corrida", false);
                f.TestRestore("pedais");
                Painter pd = Program.AllPainters().Find(x => x.Key == "pedais"); // v4.3: o padrão vem do DefaultLayout
                bool okR = tc.GetI("pedais", "largura", 0) == pd.DefWidth && Math.Abs(tc.GetF("pedais", "escala", 0) - pd.DefScale) < 0.001f && !tc.GetB("pedais", "volante", true) && !tc.GetB("pedais", "sessao_corrida", true);
                File.WriteAllText(Path.Combine(dir, "restaurar.txt"), (okR ? "OK" : "ERRO") + ": largura " + tc.GetI("pedais", "largura", 0) + ", escala " + tc.GetF("pedais", "escala", 0) + ", volante " + tc.GetB("pedais", "volante", true) + ", sessão corrida mantida " + !tc.GetB("pedais", "sessao_corrida", true));
            }
            File.WriteAllText(Path.Combine(dir, "foco.txt"), "foco mudou: " + (GetForegroundWindow() != fg0));
            // custo da prévia: aquecimento e cada quadro (avanço de 0,15 s + desenho)
            StringBuilder pc = new StringBuilder();
            Stopwatch sw = Stopwatch.StartNew();
            PreviewSample ps = new PreviewSample(app.cfg, dir, null);
            ps.Advance(131);
            pc.AppendLine(string.Format(CultureInfo.InvariantCulture, "aquecimento (131 s de corrida): {0} ms", sw.ElapsedMilliseconds));
            foreach (Painter p in Program.AllPainters())
            {
                sw.Restart();
                int n = 0, none = 0;
                for (; n < 40; n++) { ps.Advance(0.15); using (Bitmap b = ps.Draw(p.Key)) if (b == null) none++; }
                pc.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,-14} {1,6:0.00} ms por quadro  ({2:0.0}% de um núcleo a 6,7 quadros/s){3}", p.Key, sw.Elapsed.TotalMilliseconds / n,
                                            sw.Elapsed.TotalMilliseconds / n * (1000.0 / 150) / 10, none > 0 ? "  SEM PRÉVIA x" + none : ""));
            }
            File.WriteAllText(Path.Combine(dir, "previa-custo.txt"), pc.ToString(), new UTF8Encoding(false));
            f.AllowClose = true; f.Close();
            app.Quit();
        }

        /// <summary>
        /// --manual-imagens pasta (v4.2): imagens do manual do usuário, sempre da versão atual. Painel escondido pelo DWM
        /// (sem tirar o foco), com atalhos padrão e nome de liga de exemplo.
        /// Também desenha os widgets na tela de exemplo e as seis páginas do painel de páginas. Usado pelo tools\manual.ps1.
        /// </summary>
        public static void ManualShots(string dir)
        {
            Directory.CreateDirectory(dir);
            string work = Path.Combine(dir, "_trabalho"); Directory.CreateDirectory(work);
            File.WriteAllText(Path.Combine(work, "overlay.ini"), "[geral]\r\ndemo=0\r\ntravado=1\r\nbarra_de_tarefas=0\r\nabrir_painel=0\r\nescala_base=auto\r\nvisual=2\r\nmigr_tempos_jogo=1\r\n[transmissao]\r\nporta=8796\r\ntitulo=Minha Liga\r\n" /* sem migrações: layout padrão de quem instala agora */, new UTF8Encoding(false));
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            App app = new App(work, null, true);
            PanelForm f = new PanelForm(app);
            f.TestShow();
            Action<int> pump = ms => { Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { System.Windows.Forms.Application.DoEvents(); System.Threading.Thread.Sleep(5); } };
            pump(1500);
            List<Painter> order = Program.AllPainters();
            Func<string, int> W = key => order.FindIndex(p => p.Key == key);
            object[][] shots = { new object[] { "inicio", -1, null, "03_inicio" }, new object[] { "layout", -1, null, "04_layout" },
                                 new object[] { "widgets", W("relativo"), null, "05_widgets" }, new object[] { "widgets", W("paginas"), null, "06_widgets_paginas" },
                                 new object[] { "atalhos", -1, null, "07_atalhos" }, new object[] { "transmissao", -1, null, "08_transmissao" }, new object[] { "geral", -1, null, "09_geral" } };
            foreach (object[] s in shots)
            {
                f.TestPage((string)s[0], (int)s[1]);
                pump(800);
                using (Bitmap b = new Bitmap(f.Width, f.Height))
                {
                    using (Graphics g = Graphics.FromImage(b)) { IntPtr hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
                    b.Save(Path.Combine(dir, (string)s[3] + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            f.AllowClose = true; f.Close();
            app.Quit();

            // widgets: as seis páginas do painel de páginas, lado a lado (corrida de demonstração)
            Config cfg = new Config(Path.Combine(work, "paginas.ini"));
            DemoSource demo = new DemoSource(); Tracker tr = new Tracker(null);
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0;
            for (int k = 0; k < 30 * 260; k++) { c.D = demo.Step(dt); t += dt; c.Time = t; tr.Update(c.D, dt, true); }
            MfdPainter mp = new MfdPainter();
            List<Bitmap> pages = new List<Bitmap>();
            for (int k = 0; k < MfdPainter.AllPages.Length; k++) { mp.Tick(c); pages.Add(OverlayWindow.Draw(mp, c, 1f)); MfdPainter.Nav(cfg, 1, 0); }
            int pw = pages[0].Width, ph = pages[0].Height, gap = 14;
            using (Bitmap all = new Bitmap(3 * pw + 4 * gap, 2 * ph + 3 * gap))
            using (Graphics g = Graphics.FromImage(all))
            {
                g.Clear(Color.FromArgb(70, 80, 92));
                for (int k = 0; k < pages.Count; k++) g.DrawImage(pages[k], gap + (k % 3) * (pw + gap), gap + (k / 3) * (ph + gap), pw, ph);
                all.Save(Path.Combine(dir, "10_paginas.png"), System.Drawing.Imaging.ImageFormat.Png);
            }
            foreach (Bitmap b in pages) b.Dispose();
            try { Directory.Delete(work, true); } catch { }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);

        static bool GameInFront()
        {
            int pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            try { using (Process p = Process.GetProcessById(pid)) return p.ProcessName.Equals("AMS2AVX", StringComparison.OrdinalIgnoreCase) || p.ProcessName.Equals("AMS2", StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        /// <summary>
        /// Experimento da troca de câmera: espera o AMS2 ficar na frente (até 20 s), aperta UMA vez a seta para baixo
        /// (sem Enter) e compara o carro da câmera antes e depois. Serve para saber se a lista do monitor do jogo troca a
        /// câmera só com as setas. Uso: --camera-teste arquivo.txt
        /// </summary>
        public static void CameraTest(string path, int delaySeconds = 0)
        {
            StringBuilder sb = new StringBuilder();
            using (SharedMemoryReader r = new SharedMemoryReader())
            {
                if (delaySeconds > 0)
                {
                    // modo com tempo: espera o autor ir ao jogo; só aperta se o AMS2 estiver na frente e em sessão
                    System.Threading.Thread.Sleep(delaySeconds * 1000);
                    r.Read();
                    bool ok = GameInFront() && r.Connected && r.Data.InGame;
                    sb.AppendLine("depois de " + delaySeconds + " s: jogo na frente=" + GameInFront() + " conectado=" + r.Connected + " em sessao=" + (r.Connected && r.Data.InGame));
                    if (!ok) { sb.AppendLine("Nenhuma tecla enviada."); File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false)); return; }
                    SharedMemory d0 = r.Data;
                    int n0 = Math.Min(d0.mNumParticipants, SM.MAX);
                    sb.AppendLine("estado do jogo=" + d0.mGameState + "  sessao=" + d0.mSessionState + "  carros:");
                    for (int i = 0; i < n0; i++) sb.AppendLine(string.Format("  idx {0,2}  P{1,-2}  {2}", i, d0.mParticipantInfo[i].mRacePosition, d0.Name(i)));
                    Action<string> snap = label =>
                    {
                        r.Read(); SharedMemory dd = r.Data; int v = dd.mViewedParticipantIndex;
                        sb.AppendLine(string.Format("{0,-12} camera em idx {1,2}  {2}", label, v, v >= 0 && v < SM.MAX ? dd.Name(v) + " (P" + dd.mParticipantInfo[v].mRacePosition + ")" : "?"));
                    };
                    snap("inicio");
                    // ↓ + Enter, depois ↑ + Enter (volta ao piloto inicial). Seta e Enter confirmados pelo autor na lista do monitor.
                    foreach (byte vk in new byte[] { 0x28, 0x26 })
                    {
                        if (!GameInFront()) { sb.AppendLine("o jogo saiu da frente: parei"); break; }
                        byte sc = (byte)(vk == 0x28 ? 0x50 : 0x48);
                        keybd_event(vk, sc, 0x1, UIntPtr.Zero); System.Threading.Thread.Sleep(60); keybd_event(vk, sc, 0x1 | 0x2, UIntPtr.Zero);
                        System.Threading.Thread.Sleep(300);
                        if (!GameInFront()) { sb.AppendLine("o jogo saiu da frente antes do Enter: parei"); break; }
                        keybd_event(0x0D, 0x1C, 0, UIntPtr.Zero); System.Threading.Thread.Sleep(60); keybd_event(0x0D, 0x1C, 0x2, UIntPtr.Zero);
                        System.Threading.Thread.Sleep(1500);
                        snap(vk == 0x28 ? "depois de ↓+Enter" : "depois de ↑+Enter");
                    }
                    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                    return;
                }
                // começa no clique do autor num piloto da lista do monitor (jogo na frente e em sessão): assim a lista
                // do jogo está em uso quando a seta for apertada. Espera até 3 minutos.
                // gatilho: a câmera do jogo muda de piloto (efeito do clique na lista) com o jogo na frente.
                // O clique do mouse em si não aparece para outros programas com o AMS2 na frente.
                Stopwatch w = Stopwatch.StartNew();
                bool clicked = false;
                r.Read();
                int startView = r.Connected ? r.Data.mViewedParticipantIndex : -99;
                sb.AppendLine("camera no inicio: " + startView);
                while (w.ElapsedMilliseconds < 180000 && !clicked)
                {
                    System.Threading.Thread.Sleep(50);
                    r.Read();
                    if (!r.Connected) continue;
                    if (startView == -99) { startView = r.Data.mViewedParticipantIndex; continue; }
                    clicked = r.Data.InGame && r.Data.mViewedParticipantIndex != startView && GameInFront();
                }
                if (!clicked) { sb.AppendLine("Nenhum clique no jogo em sessao em 3 minutos: nenhuma tecla enviada."); File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false)); return; }
                System.Threading.Thread.Sleep(1500); // a câmera vai para o piloto clicado
                if (!GameInFront()) { sb.AppendLine("O jogo saiu da frente depois do clique: nenhuma tecla enviada."); File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false)); return; }
                r.Read();
                SharedMemory d = r.Data;
                int before = d.mViewedParticipantIndex;
                sb.AppendLine("antes: camera em " + (before >= 0 && before < SM.MAX ? d.Name(before) + " (P" + d.mParticipantInfo[before].mRacePosition + ")" : "?") + "  estado do jogo=" + d.mGameState);
                keybd_event(0x28, 0x50, 0x1, UIntPtr.Zero);           // seta para baixo (tecla estendida)
                System.Threading.Thread.Sleep(60);
                keybd_event(0x28, 0x50, 0x1 | 0x2, UIntPtr.Zero);
                for (int i = 0; i < 6; i++)
                {
                    System.Threading.Thread.Sleep(250);
                    r.Read(); d = r.Data;
                    int now = d.mViewedParticipantIndex;
                    sb.AppendLine(string.Format("+{0} ms: camera em {1}", (i + 1) * 250, now >= 0 && now < SM.MAX ? d.Name(now) + " (P" + d.mParticipantInfo[now].mRacePosition + ")" : "?"));
                }
                sb.AppendLine(d.mViewedParticipantIndex != before ? "RESULTADO: a seta trocou a camera (da para fazer o clique sem Enter)" : "RESULTADO: a camera nao mudou so com a seta");
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>
        /// Como a tela fica com as posições e escalas de um overlay.ini (cópia), antes (escala base 1) e depois (escala pelo
        /// monitor, com a mesma regra de bordas da primeira execução). Uso: --layout-teste copia.ini pasta
        /// </summary>
        public static void LayoutTest(string ini, string dir)
        {
            Directory.CreateDirectory(dir);
            Config cfg = new Config(ini);
            DemoSource demo = new DemoSource();
            Tracker tr = new Tracker(null);
            List<Painter> ps = Program.AllPainters().FindAll(p => p.Group == "piloto");
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            for (int k = 0; k < 30 * 200; k++) { c.D = demo.Step(1 / 30.0); c.Time += 1 / 30.0; tr.Update(c.D, 1 / 30.0, true); foreach (Painter p in ps) p.Tick(c); }
            Rectangle scr = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            foreach (bool depois in new[] { false, true })
            {
                cfg.Set("geral", "escala_base", depois ? "auto" : "1");
                using (Bitmap all = new Bitmap(scr.Width, scr.Height))
                {
                    using (Graphics g = Graphics.FromImage(all))
                    {
                        g.Clear(Color.FromArgb(96, 104, 112));
                        List<Painter> on = ps.FindAll(p => cfg.GetB(p.Key, "ativo", p.DefOn));
                        float[] scs = new float[on.Count];
                        RectangleF[] r0 = new RectangleF[on.Count];
                        float k = 1;
                        for (int i = 0; i < on.Count; i++)
                            using (OverlayWindow w = new OverlayWindow(on[i], cfg))
                            {
                                scs[i] = w.Scale(c);
                                float sc0 = scs[i] / w.BaseScale(c);
                                k = scs[i] / sc0;
                                SizeF s = on[i].Measure(c);
                                r0[i] = new RectangleF(cfg.GetI(on[i].Key, "x", w.Left), cfg.GetI(on[i].Key, "y", w.Top), s.Width * sc0, s.Height * sc0);
                            }
                        Point[] pos = depois ? App.AnchorScaleAll(scr, r0, k) : Array.ConvertAll(r0, rr => new Point((int)rr.X, (int)rr.Y));
                        for (int i = 0; i < on.Count; i++)
                            if (on[i].HasContent(c)) using (Bitmap b = OverlayWindow.Draw(on[i], c, scs[i])) g.DrawImage(b, pos[i].X, pos[i].Y, b.Width, b.Height);
                    }
                    all.Save(Path.Combine(dir, depois ? "tela_depois.png" : "tela_antes.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
        }

        /// <summary>Tela de TV 2560x1440 (como o monitor do autor), salva em metade do tamanho.</summary>
        static void TvScreen(List<Painter> ps, Ctx c, string file)
        {
            int W = 2560, H = 1440;
            using (Bitmap all = new Bitmap(W, H))
            {
                using (Graphics g = Graphics.FromImage(all))
                {
                    using (System.Drawing.Drawing2D.LinearGradientBrush br = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(120, 150, 175), Color.FromArgb(60, 62, 66), 90f))
                        g.FillRectangle(br, 0, 0, W, H);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(70, 72, 76)), 0, H * 0.55f, W, H * 0.45f);
                    foreach (Painter p in ps)
                        if (p.HasContent(c)) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) g.DrawImage(b, (int)(W * p.DefX), (int)(H * p.DefY), b.Width, b.Height);
                }
                using (Bitmap half = new Bitmap(W / 2, H / 2))
                {
                    using (Graphics g = Graphics.FromImage(half)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(all, 0, 0, W / 2, H / 2); }
                    half.Save(file, System.Drawing.Imaging.ImageFormat.Png);
                }
            }
        }

        static BroadcastState model;
        static int steps;

        static void Step(Ctx c, DemoSource demo, Tracker tr, List<Painter> ps, double dt)
        {
            c.D = demo.Step(dt);
            c.Time += dt;
            tr.Update(c.D, dt, true);
            if (model != null && steps++ % 3 == 0) c.B = model.Update(c.D, tr, c.Cfg, c.Time, true); // modelo da TV a ~10 Hz
            foreach (Painter p in ps) p.Tick(c);
        }
    }
}
