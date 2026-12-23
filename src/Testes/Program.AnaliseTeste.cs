using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace AMS2Overlay
{
    static partial class Program
    {
        /// <summary>
        /// --analise-teste pasta [pasta_dos_mapas] [porta] [segundos] (v5.6): pilota voltas simuladas em Interlagos (ou numa
        /// pista inventada, sem o mapa) e confere o que o LapRecorder grava e o que a página de análise recebe. Com porta e
        /// segundos, deixa o servidor no ar para abrir http://localhost:porta/transmissao/analise.html.
        /// </summary>
        static void AnalysisTest(string dir, string mapDir, int port, int seconds)
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder(); int bad = 0;
            Action<string, bool> check = (what, ok) => { sb.AppendLine((ok ? "OK    " : "ERRO: ") + what); if (!ok) bad++; };
            string vol = Path.Combine(dir, "voltas");
            const float LEN = 4295;
            DemoTrack track = mapDir == null ? null : DemoTrack.Load(mapDir, "Interlagos", "Interlagos GP", LEN, 92);
            Func<double, double> baseV = x => track != null ? track.Speed(x) : 48 + 18 * Math.Sin(x / LEN * 2 * Math.PI * 5);

            SharedMemory d = SharedMemory.CreateEmpty();
            d.mTrackLength = LEN; d.mNumParticipants = 2; d.mViewedParticipantIndex = 0; d.mGameState = SM.GAME_INGAME_PLAYING; d.mSessionState = SM.SESSION_PRACTICE;
            SM.SetStr(d.mTrackLocation, 0, 64, "Interlagos"); SM.SetStr(d.mTrackVariation, 0, 64, "Interlagos GP"); SM.SetStr(d.mCarName, 0, 64, "Audi R8 LMS GT3");
            SM.SetStr(d.mParticipantInfo[0].mName, 0, 64, "Piloto de teste"); SM.SetStr(d.mParticipantInfo[1].mName, 0, 64, "Outro piloto");
            for (int i = 0; i < 2; i++) { d.mParticipantInfo[i].mIsActive = true; d.mParticipantInfo[i].mWorldPosition = new float[3]; }
            d.mLastLapTime = -1;

            // quanto cada volta freia antes (m), variando ao longo da pista
            double[] early = { 0, 8, 14, 0, 10, 22, 6, 12, 18, 4 };
            Func<int, double, double> shift = (lap, x) => early[lap % early.Length] * (0.55 + 0.45 * Math.Sin(lap * 1.7 + x / LEN * 2 * Math.PI * 3));
            Func<int, double, double> speed = (lap, x) => Math.Min(baseV(x), baseV(x + shift(lap, x)));

            double now = 100, dt = 1 / 30.0, dist = 0, clock = 0; int lapNow = 1;
            List<double> real = new List<double>();    // tempo certo de cada volta simulada
            LapRecorder rec = new LapRecorder(vol) { Sync = true };
            int clockLag = 0, officialLag = 6;         // quadros que o relógio e o tempo oficial atrasam depois da linha
            double officialDue = -1, official = -1, frozen = -1; int lagLeft = 0;
            Action frame = () =>
            {
                double v = speed(lapNow, dist), v2 = speed(lapNow, dist + 2), acc = (v2 * v2 - v * v) / 4;
                dist += v * dt; clock += dt; now += dt;
                if (dist >= LEN)
                {
                    double over = (dist - LEN) / v, t = clock - over;
                    real.Add(t); official = t; officialDue = now + officialLag * dt;
                    if (clockLag > 0) { frozen = clock; lagLeft = clockLag; }
                    dist -= LEN; clock = over; lapNow++;
                }
                if (officialDue >= 0 && now >= officialDue) { d.mLastLapTime = (float)official; officialDue = -1; }
                double x = 0, z = 0, ax, az;
                for (int k = -3; k <= 3; k++) { if (track != null) track.At(dist + k * 5, out ax, out az); else { double s = (dist + k * 5) / LEN * 2 * Math.PI; ax = 700 * Math.Cos(s); az = 420 * Math.Sin(s) + 160 * Math.Sin(3 * s); } x += ax / 7; z += az / 7; }
                ParticipantInfo p = d.mParticipantInfo[0];
                p.mCurrentLapDistance = (float)dist; p.mCurrentLap = (uint)lapNow; p.mLapsCompleted = (uint)(lapNow - 1);
                p.mWorldPosition[0] = (float)(x + Math.Sin(lapNow * 2.1 + dist / 90)); p.mWorldPosition[2] = (float)(z + Math.Cos(lapNow * 1.3 + dist / 70));
                d.mParticipantInfo[0] = p;
                d.mSpeed = (float)v; d.mBrake = acc < -2 ? (float)Math.Min(1, -acc / 10) : 0; d.mThrottle = acc < -1 ? 0 : acc > 0.5 ? 1 : 0.5f;
                d.mSteering = (float)(0.3 * Math.Sin(dist / 120)); d.mGear = (int)Math.Max(2, Math.Min(6, v / 11));
                d.mCurrentTime = lagLeft > 0 ? (float)(frozen + (clockLag - lagLeft + 1) * dt) : (float)clock;
                if (lagLeft > 0) lagLeft--;
                rec.Update(d, now);
            };
            Action<double> drive = laps => { double target = lapNow + dist / LEN + laps; while (lapNow + dist / LEN < target) frame(); };
            Func<string[]> files = () => { if (!Directory.Exists(vol)) return new string[0]; string[] f = Directory.GetFiles(vol, "*.jsonl"); Array.Sort(f, StringComparer.Ordinal); return f; };
            Func<string, int> lapsIn = f => File.ReadAllLines(f).Length - 1;
            Func<string, int, string, double[]> field = (f, line, name) =>
            {
                string l = File.ReadAllLines(f, Encoding.UTF8)[line], tag = "\"" + name + "\":[";
                int a = l.IndexOf(tag, StringComparison.Ordinal) + tag.Length, b = l.IndexOf(']', a);
                return Array.ConvertAll(l.Substring(a, b - a).Split(','), q => double.Parse(q, CultureInfo.InvariantCulture));
            };
            Func<string, int, string, string> value = (f, line, name) =>
            {
                string l = File.ReadAllLines(f, Encoding.UTF8)[line], tag = "\"" + name + "\":";
                int a = l.IndexOf(tag, StringComparison.Ordinal) + tag.Length, b = l.IndexOfAny(new[] { ',', '}' }, a);
                return l.Substring(a, b - a);
            };

            // 1. treino: volta 1 de saída do box, voltas 2 a 10 inteiras, a 6 inválida
            d.mPitMode = SM.PIT_DRIVING_OUT; drive(0.05); d.mPitMode = SM.PIT_NONE; drive(0.97);
            check("volta de saída do box não é gravada", files().Length == 0);
            drive(4.3); d.mLapInvalidated = true; drive(0.3); d.mLapInvalidated = false; drive(4.5);
            string f1 = files().Length > 0 ? files()[0] : null;
            check("um arquivo com 9 voltas (" + (f1 == null ? 0 : lapsIn(f1)) + ")", files().Length == 1 && lapsIn(f1) == 9);
            if (f1 != null)
            {
                double worst = 0; bool mono = true, n2 = value(f1, 1, "n") == "2"; int inval = 0; string which = "";
                for (int i = 1; i <= lapsIn(f1); i++)
                {
                    worst = Math.Max(worst, Math.Abs(double.Parse(value(f1, i, "tempo"), CultureInfo.InvariantCulture) - real[i]));
                    if (value(f1, i, "invalida") == "true") { inval++; which = value(f1, i, "n"); }
                    double[] t = field(f1, i, "t"); for (int k = 1; k < t.Length; k++) if (t[k] <= t[k - 1]) mono = false;
                }
                check("numeração começa na volta 2", n2);
                check("tempo de cada volta igual ao oficial (maior diferença " + worst.ToString("0.0000", CultureInfo.InvariantCulture) + " s)", worst < 0.0015);
                check("tempo sempre crescente ao longo da volta", mono);
                check("só a volta 6 marcada como inválida (" + inval + ": " + which + ")", inval == 1 && which == "6");
                double[] pts = field(f1, 1, "x");
                check("um ponto a cada 5 m (" + pts.Length + " pontos)", pts.Length == 859);
                // freada: volta 10 (freia no ponto de referência) contra a 5 (freia antes), na 1ª freada forte
                Func<int, double> onset = line => { double[] b = field(f1, line, "f"); for (int k = 40; k < b.Length - 3; k++) if (b[k] >= 25 && b[k + 1] >= 25 && b[k + 2] >= 25) return k * 5; return -1; };
                double o3 = onset(2), o5 = onset(4), want = shift(5, o5) - shift(3, o3);
                check(string.Format(CultureInfo.InvariantCulture, "volta 5 freia {0:0} m antes da volta 3 (simulado: {1:0} m)", o3 - o5, want), Math.Abs(o3 - o5 - want) <= 8);
                check("gravação ocupa " + (new FileInfo(f1).Length / lapsIn(f1) / 1024) + " KB por volta", new FileInfo(f1).Length / lapsIn(f1) < 60000);
            }

            // 2. relógio da volta que zera 2 quadros depois da linha, e tempo oficial que nunca vem
            clockLag = 2; int before = f1 == null ? 0 : lapsIn(f1);
            drive(2); clockLag = 0;
            check("relógio atrasado na linha: as voltas continuam entrando (" + (lapsIn(f1) - before) + ")", lapsIn(f1) - before == 2);
            officialLag = 100000; before = lapsIn(f1); drive(1.2);
            double own = double.Parse(value(f1, lapsIn(f1), "tempo"), CultureInfo.InvariantCulture);
            check("sem tempo oficial em 3 s, vale o medido (erro " + Math.Abs(own - real[real.Count - 1]).ToString("0.000", CultureInfo.InvariantCulture) + " s)", lapsIn(f1) - before >= 1 && Math.Abs(own - real[real.Count - 1]) < 0.05);
            officialLag = 6;

            // 3. o que não pode entrar: câmera em outro carro, entrada no box, guincho
            before = lapsIn(f1);
            drive(0.3); d.mViewedParticipantIndex = 1; frame(); frame(); d.mViewedParticipantIndex = 0; frame(); drive(0.9);
            int afterCam = 0; foreach (string f in files()) afterCam += lapsIn(f);
            check("câmera em outro carro no meio da volta: ela não entra (" + (afterCam - before) + ")", afterCam == before);
            drive(0.5); d.mPitMode = SM.PIT_DRIVING_INTO; frame(); d.mPitMode = SM.PIT_NONE; drive(0.6);
            int afterPit = 0; foreach (string f in files()) afterPit += lapsIn(f);
            // a volta 14, inteira entre a câmera e o box, entra; e no mesmo arquivo de antes da troca de câmera
            check("volta com passagem no box não entra; a anterior entra no mesmo arquivo (" + (afterPit - before) + ")", afterPit == before + 1 && files().Length == 1);
            drive(0.4); dist += 900; drive(0.5);
            int afterJump = 0; foreach (string f in files()) afterJump += lapsIn(f);
            check("volta com salto de posição (guincho) não entra", afterJump == before + 1);

            // 4. sessão nova em outro arquivo: classificação, e corrida reiniciada (o número da volta recomeça)
            d.mSessionState = SM.SESSION_QUALIFY; SM.SetStr(d.mCarName, 0, 64, "Porsche 911 GT3 R"); drive(2.2);
            string[] fs = files();
            check("classificação vai para outro arquivo (" + fs.Length + " arquivos)", fs.Length == 2);

            d.mSessionState = SM.SESSION_RACE; drive(1.4); lapNow = 1; d.mGameState = SM.GAME_INGAME_RESTARTING; frame(); d.mGameState = SM.GAME_INGAME_PLAYING; dist = 5; clock = 0; drive(2.2);
            fs = files();
            check("corrida reiniciada vai para outro arquivo (" + fs.Length + " arquivos)", fs.Length == 4);
            int nfiles = fs.Length;

            // 5. o que a página recebe
            string list = LapStore.List(vol);
            check("lista: " + nfiles + " sessões, com tipo e sem os pontos", list.Split(new[] { "\"id\":" }, StringSplitOptions.None).Length == nfiles + 1 && list.Contains("Classificação") && list.Contains("Treino") && !list.Contains("\"t\":["));
            check("sessão inexistente ou com caminho: recusada", LapStore.Session(vol, "nada") == null && LapStore.Session(vol, "..\\analise") == null && LapStore.Session(vol, "../voltas/x") == null);
            File.AppendAllText(f1, "{\"n\":99,\"tempo\":1"); // linha pela metade (queda de energia)
            string whole = LapStore.Session(vol, Path.GetFileNameWithoutExtension(f1));
            check("linha pela metade fica de fora", whole != null && !whole.Contains("\"n\":99") && whole.EndsWith("}]"));

            // 5b. nada é apagado e todas as sessões ficam na lista (pedido do autor, 13/12). O padrão são 40 arquivos; com
            // a variável AMS2_ANALISE_ARQUIVOS dá para medir uma pasta grande (500 arquivos = ~210 MB).
            string full = Path.Combine(dir, "cheia"); Directory.CreateDirectory(full);
            int old; if (!int.TryParse(Environment.GetEnvironmentVariable("AMS2_ANALISE_ARQUIVOS"), out old)) old = 40;
            long bytes = 0;
            for (int i = 0; i < old; i++) { string g = Path.Combine(full, "2025-01-01_" + i.ToString("000000") + "_Pista_Carro.jsonl"); File.Copy(f1, g); bytes += new FileInfo(g).Length; }
            rec = new LapRecorder(full) { Sync = true }; drive(2.2);
            int kept = Directory.GetFiles(full, "*.jsonl").Length;
            check("pasta com " + bytes / 1024 / 1024 + " MB: as " + old + " sessões antigas ficam e a nova entra (" + kept + ")", rec.Saved > 0 && kept == old + 1);
            Func<string, int> sessions = s => s.Split(new[] { "\"id\":" }, StringSplitOptions.None).Length - 1;
            Func<string, int> lapsListed = s => s.Split(new[] { "\"tempo\":" }, StringSplitOptions.None).Length - 1;
            Stopwatch ls = Stopwatch.StartNew(); string all = LapStore.List(full); double cold = ls.Elapsed.TotalSeconds;
            check("a lista mostra todas as sessões", sessions(all) == kept);
            LapStore.Forget(); ls.Restart(); string again = LapStore.List(full); double warm = ls.Elapsed.TotalSeconds;
            check("ao reabrir o overlay, a lista vem do índice e é igual", again == all && File.Exists(Path.Combine(full, "indice.txt")));
            drive(1); LapStore.Forget();
            check("volta nova numa sessão já listada aparece", lapsListed(LapStore.List(full)) == lapsListed(all) + 1);
            File.WriteAllText(Path.Combine(full, "indice.txt"), "lixo\t12\t{\nx"); LapStore.Forget();
            check("índice estragado: a lista se refaz pelas voltas", sessions(LapStore.List(full)) == kept);
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "lista com {0} sessões: {1:0.00} s sem índice, {2:0.000} s com índice", kept, cold, warm));
            Directory.Delete(full, true);

            // 6. custo por quadro
            LapRecorder cost = new LapRecorder(Path.Combine(dir, "custo")); Stopwatch sw = Stopwatch.StartNew();
            for (int k = 0; k < 60000; k++) cost.Update(d, now + k * dt);
            double us = sw.Elapsed.TotalMilliseconds * 1000 / 60000;
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "custo: {0:0.00} µs por quadro = {1:0.0000}% de um núcleo a 30 quadros por segundo", us, us * 30 / 10000));

            // 7. servidor só da análise: a página e as voltas abrem, o resto não; as voltas não vão para outros sites
            string root = Path.GetFullPath(Path.Combine(dir, @"..\..\..\transmissao"));
            int tp = port > 0 ? port : 8798;
            BroadcastServer srv = new BroadcastServer(root, tp) { LapsDir = vol, AnalysisOnly = true };
            srv.Start();
            Func<string, string> get = path =>
            {
                try
                {
                    HttpWebRequest rq = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + tp + path); rq.Proxy = null; rq.Timeout = 5000;
                    using (HttpWebResponse rs = (HttpWebResponse)rq.GetResponse()) using (StreamReader r = new StreamReader(rs.GetResponseStream(), Encoding.UTF8))
                        return (int)rs.StatusCode + "|" + rs.Headers["Access-Control-Allow-Origin"] + "|" + r.ReadToEnd();
                }
                catch (WebException ex) { HttpWebResponse rs = ex.Response as HttpWebResponse; return rs == null ? "sem resposta" : (int)rs.StatusCode + "||"; }
            };
            string g1 = get("/api/voltas"), g2 = get("/api/voltas/" + Uri.EscapeDataString(Path.GetFileNameWithoutExtension(f1))), g3 = get("/api/voltas/nada"), g4 = get("/api/estado"), g5 = get("/transmissao/analise.html");
            check("servidor: lista e sessão sem liberar para outros sites", g1.StartsWith("200||[") && g2.StartsWith("200||["));
            check("servidor: sessão inexistente responde 404", g3.StartsWith("404"));
            check("servidor só da análise: dados da transmissão fechados, página aberta", g4.StartsWith("404") && g5.StartsWith("200"));
            if (seconds > 0) Thread.Sleep(seconds * 1000);
            srv.Dispose();

            // 8. exe sozinho (v5.9.1): sem a pasta, as páginas vêm de dentro dele; com a pasta, ela vale mais
            string loose = Path.Combine(dir, "transmissao");
            tp++;
            srv = new BroadcastServer(loose, tp) { LapsDir = vol };
            srv.Start();
            string[] pages = { "index", "analise", "tudo", "torre", "piloto", "batalha", "eventos", "punicoes", "resultado", "sessao", "volta" };
            check("exe sozinho: as " + pages.Length + " páginas abrem", Array.TrueForAll(pages, p => get("/transmissao/" + p + ".html").StartsWith("200")));
            check("exe sozinho: estilo e script abrem", get("/transmissao/transmissao.css").StartsWith("200") && get("/transmissao/transmissao.js").StartsWith("200"));
            check("exe sozinho: o endereço curto leva ao índice", get("/").StartsWith("200"));
            check("exe sozinho: arquivo que não existe responde 404", get("/transmissao/nada.html").StartsWith("404"));
            check("o mapa saiu (v5.9.2): sem página e sem dados", get("/transmissao/mapa.html").StartsWith("404") && get("/api/mapa").StartsWith("404"));
            check("exe sozinho: nada fora da pasta", !get("/transmissao/..%5C..%5Canalise.txt").StartsWith("200"));
            check("a lista de pilotos não vai dentro do exe", BroadcastServer.ReadEmbedded("pilotos.csv") == null && get("/transmissao/pilotos.csv").StartsWith("404"));
            if (Directory.Exists(root)) check("as páginas de dentro do exe são iguais às da pasta", Array.TrueForAll(Directory.GetFiles(root), f =>
            {
                byte[] e = BroadcastServer.ReadEmbedded(Path.GetFileName(f));
                return Path.GetFileName(f) == "pilotos.csv" ? e == null : e != null && Convert.ToBase64String(e) == Convert.ToBase64String(File.ReadAllBytes(f));
            }));
            Directory.CreateDirectory(loose); File.WriteAllText(Path.Combine(loose, "index.html"), "pagina da pasta");
            check("com a pasta, a página dela vale mais que a de dentro do exe", get("/transmissao/index.html").EndsWith("pagina da pasta"));
            srv.Dispose();

            sb.Insert(0, (bad == 0 ? "análise: todos os casos certos" : "análise: " + bad + " ERRO(S)") + "\r\n");
            File.WriteAllText(Path.Combine(dir, "analise.txt"), sb.ToString(), new UTF8Encoding(true));
        }
    }
}
