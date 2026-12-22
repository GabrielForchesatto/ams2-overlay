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
    static partial class Program
    {
        public const string Version = "5.9.1";
        // v4.1: dois canais do mesmo código (teste e prod). O de teste é compilado com /define:TESTE
        // (compilar.ps1 -Canal teste). Só um roda por vez: abrir um fecha o outro.
#if TESTE
        public const bool Teste = true;
        public const string Channel = "teste";
#else
        public const bool Teste = false;
        public const string Channel = "prod";
#endif
        /// <summary>"4.0" ou "4.0 TESTE": o que aparece na tela.</summary>
        public static string VersionLabel { get { return Teste ? Version + " TESTE" : Version; } }
        /// <summary>Nome dos objetos do Windows de cada canal (mutex, eventos).</summary>
        static string SyncPrefix = "AMS2Overlay_Livre_"; // os testes usam outro prefixo, para não mexer no overlay aberto
        static string Sync(string what, string channel) { return SyncPrefix + what + (channel == "teste" ? "_teste" : ""); }
        /// <summary>Teste do launcher (--painel-teste): sem ícone na bandeja, sem registrar atalhos e sem mostrar widgets na tela.</summary>
        internal static bool TestMode;

        [STAThread]
        static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string cmd = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            string arg = args.Length > 1 ? args[1] : null;
            foreach (string a in args) if (a == "--sem-cache") Theme.UseCache = false; // só para comparar o visual
            if (cmd == "--snapshot") { Snapshot(arg ?? Path.Combine(baseDir, "snapshots")); return 0; }
            // v4.1, testes do "um por vez" (com nomes próprios): segura o canal até receber o pedido para sair; pede para o outro fechar
            if (cmd == "--segurar-canal") { SyncPrefix = "AMS2Overlay_TesteCanal_"; HoldChannel(arg); return 0; }
            if (cmd == "--fechar-outro-teste") { SyncPrefix = "AMS2Overlay_TesteCanal_"; CloseOtherTest(arg); return 0; }
            if (cmd == "--manual-imagens") { TestMode = true; Bench.ManualShots(arg ?? Path.Combine(baseDir, "manual-imagens")); return 0; }
            if (cmd == "--paginas-teste") { PagesTest(arg ?? Path.Combine(baseDir, "paginas")); return 0; }
            if (cmd == "--analise-teste") { AnalysisTest(arg ?? Path.Combine(baseDir, "analise"), args.Length > 2 ? args[2] : null, args.Length > 3 ? int.Parse(args[3]) : 0, args.Length > 4 ? int.Parse(args[4]) : 0); return 0; }
            if (cmd == "--combustivel-teste"){ FuelTest(arg ?? Path.Combine(baseDir, "combustivel")); return 0; }
            if (cmd == "--correndo-teste"){ RunningTest(arg ?? Path.Combine(baseDir, "correndo")); return 0; }
            if (cmd == "--transferencia-teste"){ TransferTest(arg ?? Path.Combine(baseDir, "transferencia")); return 0; }
            if (cmd == "--auditoria-teste") { AuditTest(arg ?? Path.Combine(baseDir, "auditoria")); return 0; }
            if (cmd == "--texto-teste") { TextTest(arg ?? Path.Combine(baseDir, "texto-teste"), args.Length > 2 ? args[2] : null, args.Length > 3 ? args[3] : null); return 0; }
            if (cmd == "--selftest") { SelfTest(arg ?? Path.Combine(baseDir, "selftest.txt")); return 0; }
            if (cmd == "--icon") { WriteIcon(arg ?? Path.Combine(baseDir, "icone.ico")); return 0; }
            if (cmd == "--bench") { Bench.Run(arg ?? Path.Combine(baseDir, "bench.txt")); return 0; }
            if (cmd == "--transmissao-teste")
            {
                Bench.RunBroadcastTest(arg ?? baseDir, args.Length > 2 ? int.Parse(args[2]) : 8799, args.Length > 3 ? int.Parse(args[3]) : 120,
                                       Array.IndexOf(args, "resultado") >= 0);
                return 0;
            }
            if (cmd == "--atalhos-teste") { Bench.HotkeysTest(arg ?? Path.Combine(baseDir, "atalhos-teste.txt")); return 0; }
            if (cmd == "--painel-teste") { TestMode = true; Bench.PanelTest(arg ?? Path.Combine(baseDir, "painel-teste"), args.Length > 2 ? float.Parse(args[2], CultureInfo.InvariantCulture) : 0); return 0; }
            if (cmd == "--layout-v2-teste" && args.Length > 2) { Bench.LayoutV2Test(args[1], args[2]); return 0; }
            if (cmd == "--layout-teste" && args.Length > 2) { Bench.LayoutTest(args[1], args[2]); return 0; }
            if (cmd == "--camera-teste") { Bench.CameraTest(arg ?? Path.Combine(baseDir, "camera-teste.txt"), args.Length > 2 ? int.Parse(args[2]) : 0); return 0; }
            if (cmd == "--demo-tv-teste") { Bench.TvDemoTest(arg ?? Path.Combine(baseDir, "demo-tv")); return 0; }
            if (cmd == "--demo-pista-teste" && args.Length > 4)
            {
                Bench.TrackDemoTest(args[1], args[2], args[3], float.Parse(args[4], CultureInfo.InvariantCulture),
                                    args.Length > 5 ? float.Parse(args[5], CultureInfo.InvariantCulture) : 0);
                return 0;
            }
            if (cmd == "--bench-janelas") { TestMode = true; Bench.RunWindows(arg ?? Path.Combine(baseDir, "bench-janelas.txt")); return 0; }

            bool created;
            using (EventWaitHandle showPanel = new EventWaitHandle(false, EventResetMode.AutoReset, Sync("painel", Channel)))
            using (EventWaitHandle quitMe = new EventWaitHandle(false, EventResetMode.AutoReset, Sync("sair", Channel)))
            using (Mutex m = new Mutex(true, Sync("single", Channel), out created))
            {
                if (!created)
                {
                    // Já está rodando: pede para a cópia aberta mostrar o painel.
                    showPanel.Set();
                    return 0;
                }
                CloseOtherChannel();
                quitEvent = quitMe;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // Prioridade abaixo do normal: se a CPU apertar, o jogo sempre passa na frente do overlay.
                try { using (Process me = Process.GetCurrentProcess()) me.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                bool quiet = Array.IndexOf(args, "--bandeja") >= 0; // início silencioso: sem abrir o painel
                Application.Run(new App(baseDir, showPanel, quiet));
            }
            return 0;
        }

        /// <summary>Evento que o outro canal usa para pedir que este feche (lido no Tick do App).</summary>
        internal static EventWaitHandle quitEvent;

        /// <summary>
        /// Um por vez (v4.1): se o outro canal estiver aberto, pede para ele fechar (ele salva as posições e sai) e espera
        /// até 5 s. Sem resposta (versão antiga, sem o evento), segue assim mesmo.
        /// </summary>
        static void CloseOtherChannel()
        {
            string other = Teste ? "prod" : "teste";
            Mutex om;
            if (!Mutex.TryOpenExisting(Sync("single", other), out om)) return;
            using (om)
            {
                EventWaitHandle q;
                if (EventWaitHandle.TryOpenExisting(Sync("sair", other), out q)) using (q) q.Set();
                try { if (om.WaitOne(5000)) om.ReleaseMutex(); }
                catch (AbandonedMutexException) { }
            }
        }

        static void HoldChannel(string outFile)
        {
            bool created;
            using (EventWaitHandle q = new EventWaitHandle(false, EventResetMode.AutoReset, Sync("sair", Channel)))
            using (Mutex m = new Mutex(true, Sync("single", Channel), out created))
            {
                File.WriteAllText(outFile + ".pronto", "");
                bool asked = q.WaitOne(30000);
                File.WriteAllText(outFile, Channel + (asked ? " recebeu o pedido e saiu" : " NÃO recebeu o pedido (30 s)"));
                if (created) m.ReleaseMutex();
            }
        }

        static void CloseOtherTest(string outFile)
        {
            string other = Teste ? "prod" : "teste";
            Stopwatch sw = Stopwatch.StartNew();
            CloseOtherChannel();
            Mutex om; bool still = Mutex.TryOpenExisting(Sync("single", other), out om);
            bool free = true;
            if (still) using (om) { try { free = om.WaitOne(0); if (free) om.ReleaseMutex(); } catch (AbandonedMutexException) { free = true; } }
            File.WriteAllText(outFile, Channel + " abriu: o " + other + (free ? " liberou" : " CONTINUA ABERTO") + " em " + sw.ElapsedMilliseconds + " ms");
        }

        /// <summary>Todos os widgets, já com o layout padrão (v4.3: DefaultLayout).</summary>
        public static List<Painter> AllPainters() { List<Painter> l = AllPaintersRaw(); foreach (Painter p in l) DefaultLayout.Apply(p); return l; }

        static List<Painter> AllPaintersRaw()
        {
            return new List<Painter> {
                new RelativePainter(), new StandingsPainter(), new InputsPainter(), new DashPainter(),
                new TyresPainter(), new FuelPainter(), new DeltaPainter(), new SessionPainter(),
                new FlagPainter(), new PenaltyPainter(), new CarPainter(), new MfdPainter(),
                // gráficos de TV (modo transmissão)
                new TvTowerPainter(), new TvSessionPainter(), new TvFocusPainter(), new TvBattlePainter(),
                new TvMapPainter(), new TvEventsPainter(), new TvPenaltyPainter(), new TvTimingTowerPainter(), new TvImprovePainter() }; // v5.2: torre igual à do OBS; v5.5: volta melhor // o quadro completo (TvResultPainter) fica dentro da torre desde a 2.4
        }

        public static Bitmap Logo(int size)
        {
            Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                Theme.Prepare(g);
                g.Clear(Color.Transparent);
                float s = size / 32f;
                Theme.Round(g, Color.FromArgb(255, 14, 16, 20), 0, 0, size, size, 6 * s);
                Theme.Fill(g, Theme.Accent, 4 * s, 22 * s, 24 * s, 4 * s);
                Theme.Fill(g, Theme.Red, 4 * s, 22 * s, 7 * s, 4 * s);
                Theme.Txt(g, "A2", new Font("Segoe UI", 15 * s, FontStyle.Bold, GraphicsUnit.Pixel), Color.White, 0, 0, size, 22 * s, 0);
            }
            return b;
        }

        /// <summary>Ícone .ico com imagens PNG embutidas (16, 32, 48, 256).</summary>
        static void WriteIcon(string path)
        {
            int[] sizes = { 16, 32, 48, 256 };
            List<byte[]> pngs = new List<byte[]>();
            foreach (int s in sizes)
                using (Bitmap b = Logo(s)) using (MemoryStream ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); pngs.Add(ms.ToArray()); }
            using (BinaryWriter w = new BinaryWriter(File.Create(path)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (byte[] p in pngs) w.Write(p);
            }
        }
    }
}
