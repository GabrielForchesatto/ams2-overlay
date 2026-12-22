using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace AMS2Overlay
{
    /// <summary>
    /// v5.6: grava cada volta inteira do carro em foco para a Análise de voltas (transmissao\analise.html).
    /// Um ponto a cada ~5 m de pista: tempo, velocidade, freio, acelerador, volante, marcha e posição no mundo.
    /// - Só entra volta vista de linha a linha: a 1ª volta da corrida, a de saída e a de entrada do box ficam de fora.
    /// - Um arquivo por sessão em voltas\ (cabeçalho na 1ª linha e uma volta por linha), gravado fora do laço do overlay.
    /// - Nada é apagado: as voltas ficam até o usuário apagar a pasta (pedido do autor, 13/12).
    /// - O tempo é o oficial do jogo; se ele não publicar em 3 s, vale o medido.
    /// </summary>
    public sealed class LapRecorder
    {
        const float STEP = 5f;
        const double WAIT_OFFICIAL = 3, WAIT_LINE = 1, NEW_SESSION_GAP = 1200;
        const int T = 0, V = 1, BRK = 2, THR = 3, STR = 4, GEAR = 5, PX = 6, PZ = 7, FIELDS = 8;

        readonly string dir;
        readonly object fileGate = new object();

        // sessão
        string key, file, header, info; // info = pista, carro, piloto e tipo; header = info com a versão e o início
        int lastLapNo;
        double lastSeen = -1;

        // sessões desta ida à pista: olhar outro carro e voltar continua no mesmo arquivo
        sealed class Sess { public string File, Header, Info; public int LastLap; public double Seen; }
        readonly Dictionary<string, Sess> sessions = new Dictionary<string, Sess>();
        readonly HashSet<string> used = new HashSet<string>(); // nomes já usados: duas sessões nunca dividem um arquivo

        // volta em curso
        float len, step; int n;
        float[][] cur; int next;
        bool active, invalid, marked;
        int lapNo; float lastLapBefore;
        float[] prev; float prevDist; bool hasPrev;
        double holdSince = -1;

        // volta fechada, à espera do tempo oficial
        sealed class Closed { public float[][] Data; public int N, Lap; public bool Invalid; public float Own, Before; public double Since; }
        Closed pending;

        /// <summary>Voltas gravadas desde que o overlay abriu (para os testes).</summary>
        public int Saved { get; private set; }
        /// <summary>Teste: grava na hora, sem a thread do pool.</summary>
        internal bool Sync;

        public LapRecorder(string dir) { this.dir = dir; }

        public void Update(SharedMemory d, double now)
        {
            if (dir == null || d == null) return;
            if (d.mGameState == SM.GAME_INGAME_PAUSED) { lastSeen = now; return; } // o relógio da volta também para
            int p = d.Player;
            bool driving = d.mGameState == SM.GAME_INGAME_PLAYING && p >= 0 && d.mTrackLength >= 200 &&
                           d.mSessionState != SM.SESSION_INVALID && d.mSessionState != SM.SESSION_FORMATION_LAP;
            if (!driving)
            {
                Finish(d, now, true);
                Drop();
                if (d.mGameState == SM.GAME_FRONT_END || d.mGameState == SM.GAME_EXITED) { key = null; sessions.Clear(); } // saiu para o menu: a próxima é outra sessão
                return;
            }
            string k = d.Track() + "|" + (int)Math.Round(d.mTrackLength) + "|" + d.mSessionState + "|" + SM.Str(d.mCarName) + "|" + d.Name(p);
            if (k != key || (lastSeen >= 0 && now - lastSeen > NEW_SESSION_GAP)) { Finish(d, now, true); Drop(); NewSession(d, k, p, now); }
            lastSeen = now;
            Finish(d, now, false);

            ParticipantInfo me = d.mParticipantInfo[p];
            float ct = d.mCurrentTime, dist = me.mCurrentLapDistance;
            if (d.mPitMode != SM.PIT_NONE || ct < 0 || me.mWorldPosition == null) { Drop(); return; }
            float[] s = { ct, d.mSpeed * 3.6f, d.mBrake * 100, d.mThrottle * 100, d.mSteering * 100, d.mGear, me.mWorldPosition[0], me.mWorldPosition[2] };
            if (!hasPrev) { Remember(s, dist); return; }

            // a linha: a distância volta a zero e o relógio da volta recomeça, às vezes com um quadro de diferença entre os dois
            bool wrap = prevDist > len * 0.9f && dist < len * 0.1f;
            bool reset = ct < prev[T] - 2;
            if (wrap != reset && (wrap || (dist > len * 0.9f && prevDist > len * 0.9f)))
            {
                if (holdSince < 0) holdSince = now;
                if (now - holdSince > WAIT_LINE) Drop();
                return;
            }
            holdSince = -1;
            if (wrap) { Close(now); Open(s, dist, d.mLastLapTime); Remember(s, dist); return; }

            float adv = dist - prevDist;
            if (reset || adv < -30 || adv > 200) { Drop(); Remember(s, dist); return; } // reinício, guincho ou teleporte
            if (active)
            {
                Fill(prev, prevDist, s, dist);
                if (ct > 2)
                {
                    if (!marked) { marked = true; lapNo = (int)me.mCurrentLap; lastLapBefore = d.mLastLapTime; }
                    if (d.mLapInvalidated) invalid = true;
                }
            }
            Remember(s, dist);
        }

        /// <summary>Ao sair do overlay: grava a volta que esperava o tempo oficial.</summary>
        public void Flush() { if (pending != null) Save(pending, pending.Own, true); pending = null; }

        void Remember(float[] s, float dist) { prev = s; prevDist = dist; hasPrev = true; }
        void Drop() { active = false; hasPrev = false; holdSince = -1; }

        void NewSession(SharedMemory d, string k, int p, double now)
        {
            if (key != null) sessions[key] = new Sess { File = file, Header = header, Info = info, LastLap = lastLapNo, Seen = lastSeen };
            key = k; file = null; lastLapNo = 0;
            len = d.mTrackLength; n = Math.Max(50, (int)Math.Round(len / STEP)); step = len / n;
            string kind = d.mSessionState == SM.SESSION_QUALIFY ? "Classificação" : d.mSessionState == SM.SESSION_RACE ? "Corrida" : d.mSessionState == SM.SESSION_TIME_ATTACK ? "Contra o relógio" : "Treino";
            Sess old;
            if (sessions.TryGetValue(k, out old) && now - old.Seen <= NEW_SESSION_GAP) { file = old.File; header = old.Header; info = old.Info; lastLapNo = old.LastLap; return; }
            info = "\"pista\":" + J.Q(d.TrackName()) + ",\"carro\":" + J.Q(SM.Str(d.mCarName)) + ",\"piloto\":" + J.Q(d.Name(p)) + ",\"tipo\":" + J.Q(kind) +
                     ",\"comprimento\":" + J.F(len, "0.0") + ",\"pontos\":" + n;
        }

        /// <summary>Começa a volta na linha, entre a última amostra da volta anterior e a primeira da nova.</summary>
        void Open(float[] s, float dist, float lastLap)
        {
            active = true; invalid = false; marked = false; lapNo = 0; lastLapBefore = lastLap; next = 0;
            cur = new float[FIELDS][];
            for (int f = 0; f < FIELDS; f++) cur[f] = new float[n];
            float[] line = AtLine(s, dist); line[T] = 0;
            Fill(line, 0, s, dist);
        }

        float[] AtLine(float[] s, float dist)
        {
            float a = Math.Max(0, len - prevDist), f = a + dist > 0 ? a / (a + dist) : 0;
            float[] r = new float[FIELDS];
            for (int i = 0; i < FIELDS; i++) r[i] = i == GEAR ? prev[i] : prev[i] + (s[i] - prev[i]) * f;
            return r;
        }

        void Fill(float[] a, float da, float[] b, float db)
        {
            while (next < n && next * step <= db)
            {
                float f = db > da ? Math.Max(0, Math.Min(1, (next * step - da) / (db - da))) : 1;
                for (int i = 0; i < FIELDS; i++) cur[i][next] = i == GEAR ? (f < 0.5f ? a[i] : b[i]) : a[i] + (b[i] - a[i]) * f;
                next++;
            }
        }

        void Close(double now)
        {
            if (!active) return;
            active = false;
            float own = prev[T] + (len - prevDist) / Math.Max(1, prev[V] / 3.6f);
            float[] end = (float[])prev.Clone(); end[T] = own;
            Fill(prev, prevDist, end, len);
            if (next < n || !marked || own < 10) return;
            if (pending != null) Save(pending, pending.Own, false);
            pending = new Closed { Data = cur, N = n, Lap = lapNo, Invalid = invalid, Own = own, Before = lastLapBefore, Since = now };
        }

        /// <summary>Fecha a volta com o tempo oficial assim que o jogo o publica (ou com o medido, depois de 3 s).</summary>
        void Finish(SharedMemory d, double now, bool force)
        {
            if (pending == null) return;
            float off = d.mLastLapTime;
            if (off > 0 && off != pending.Before && Math.Abs(off - pending.Own) < 1) Save(pending, off, false);
            else if (force || now - pending.Since > WAIT_OFFICIAL) Save(pending, pending.Own, false);
            else return;
            pending = null;
        }

        void Save(Closed c, float time, bool wait)
        {
            // número de volta que não cresceu: a sessão recomeçou, então é outro arquivo
            if (file == null || c.Lap <= lastLapNo)
            {
                DateTime t = DateTime.Now;
                StringBuilder nm = new StringBuilder(t.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + "_");
                string[] parts = key == null ? new string[0] : key.Split('|');
                foreach (char ch in parts.Length > 3 ? parts[0] + "_" + parts[3] : "sessao") nm.Append(char.IsLetterOrDigit(ch) ? ch : '_');
                string bas = nm.ToString(); for (int i = 2; !used.Add(nm.ToString()); i++) { nm.Length = 0; nm.Append(bas).Append('_').Append(i); }
                file = Path.Combine(dir, nm + ".jsonl");
                header = "\"versao\":1,\"inicio\":" + J.Q(t.AddSeconds(-time).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture)) + "," + info;
            }
            lastLapNo = c.Lap;
            Saved++;
            string f = file, h = header;
            if (wait || Sync) Write(f, h, c, time);
            else ThreadPool.QueueUserWorkItem(_ => Write(f, h, c, time));
        }

        static readonly string[] Names = { "t", "v", "f", "a", "w", "m", "x", "z" };
        static readonly string[] Formats = { "0.000", "0.0", "0", "0", "0", "0", "0.00", "0.00" };

        void Write(string f, string h, Closed c, float time)
        {
            try
            {
                StringBuilder sb = new StringBuilder(c.N * 40);
                // os campos curtos vêm antes de "t": a lista de sessões lê só até ali (LapStore)
                sb.Append("{\"n\":").Append(c.Lap).Append(",\"tempo\":").Append(J.F(time, "0.000")).Append(",\"invalida\":").Append(J.B(c.Invalid));
                for (int i = 0; i < FIELDS; i++)
                {
                    sb.Append(",\"").Append(Names[i]).Append("\":[");
                    for (int k = 0; k < c.N; k++) { if (k > 0) sb.Append(','); sb.Append(J.F(c.Data[i][k], Formats[i])); }
                    sb.Append(']');
                }
                sb.Append("}\n");
                lock (fileGate)
                {
                    bool fresh = !File.Exists(f);
                    if (fresh) { Directory.CreateDirectory(dir); sb.Insert(0, "{" + h + "}\n"); }
                    byte[] b = new UTF8Encoding(false).GetBytes(sb.ToString());
                    using (FileStream fs = new FileStream(f, FileMode.Append, FileAccess.Write, FileShare.Read)) fs.Write(b, 0, b.Length);
                }
            }
            catch { } // disco cheio ou pasta sem permissão: a corrida segue
        }
    }

    /// <summary>v5.6: lê as voltas gravadas para a página de análise (/api/voltas e /api/voltas/sessão).</summary>
    static class LapStore
    {
        sealed class Item { public long Size; public string Json; }
        static readonly Dictionary<string, Item> cache = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
        // A primeira leitura de cada arquivo é lenta (o Windows Defender o examina): com 509 sessões (210 MB), a lista levou de
        // 3,6 a 72 s sem índice e 0,01 s com ele (13/12). O índice guarda o resumo e o tamanho de cada sessão, e só o arquivo novo ou que cresceu é aberto.
        // Pode ser apagado: ele se refaz pelas voltas.
        const string INDEX = "indice.txt";
        static string indexDir; static bool indexDirty;

        static void LoadIndex(string dir)
        {
            if (string.Equals(indexDir, dir, StringComparison.OrdinalIgnoreCase)) return;
            indexDir = dir; cache.Clear(); indexDirty = false;
            try
            {
                string f = Path.Combine(dir, INDEX);
                if (!File.Exists(f)) return;
                foreach (string l in File.ReadAllLines(f, Encoding.UTF8)) // nome TAB tamanho TAB resumo
                {
                    string[] p = l.Split(new[] { '\t' }, 3); long size;
                    if (p.Length == 3 && long.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out size) && p[2].StartsWith("{", StringComparison.Ordinal) && p[2].EndsWith("]}", StringComparison.Ordinal))
                        cache[p[0]] = new Item { Size = size, Json = p[2] };
                }
            }
            catch { cache.Clear(); }
        }

        static void SaveIndex(string dir)
        {
            if (!indexDirty) return;
            indexDirty = false;
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, Item> kv in cache) if (kv.Value.Json != null) sb.Append(kv.Key).Append('\t').Append(kv.Value.Size.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(kv.Value.Json).Append('\n');
                File.WriteAllText(Path.Combine(dir, INDEX), sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        /// <summary>Teste: esquece o que está na memória, como se o overlay abrisse de novo.</summary>
        internal static void Forget() { lock (cache) { indexDir = null; cache.Clear(); } }

        static IEnumerable<string> Lines(string f)
        {
            using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader r = new StreamReader(fs, Encoding.UTF8))
            {
                string l;
                while ((l = r.ReadLine()) != null) if (l.Length > 2 && l[0] == '{' && l[l.Length - 1] == '}') yield return l; // linha pela metade fica de fora
            }
        }

        /// <summary>Sessões da mais nova para a mais antiga, com número, tempo e validade de cada volta (sem os pontos).</summary>
        public static string List(string dir)
        {
            StringBuilder sb = new StringBuilder("[");
            if (dir != null && Directory.Exists(dir))
            {
                FileInfo[] fs = new DirectoryInfo(dir).GetFiles("*.jsonl");
                Array.Sort(fs, (a, b) => string.CompareOrdinal(b.Name, a.Name));
                lock (cache)
                {
                    LoadIndex(dir);
                    for (int i = 0; i < fs.Length; i++)
                    {
                        string j = Summary(fs[i]);
                        if (j == null) continue;
                        if (sb.Length > 1) sb.Append(',');
                        sb.Append(j);
                    }
                    SaveIndex(dir);
                }
            }
            return sb.Append(']').ToString();
        }

        static string Summary(FileInfo f)
        {
            {
                Item it;
                if (cache.TryGetValue(f.Name, out it) && it.Size == f.Length) return it.Json;
                try
                {
                    StringBuilder sb = new StringBuilder(); int laps = 0;
                    foreach (string l in Lines(f.FullName))
                    {
                        if (sb.Length == 0) { sb.Append("{\"id\":").Append(J.Q(Path.GetFileNameWithoutExtension(f.Name))).Append(',').Append(l, 1, l.Length - 2).Append(",\"voltas\":["); continue; }
                        int cut = l.IndexOf(",\"t\":", StringComparison.Ordinal);
                        if (cut < 0) continue;
                        if (laps++ > 0) sb.Append(',');
                        sb.Append(l, 0, cut).Append('}');
                    }
                    string json = laps == 0 ? null : sb.Append("]}").ToString();
                    cache[f.Name] = new Item { Size = f.Length, Json = json }; indexDirty = true;
                    return json;
                }
                catch { return null; }
            }
        }

        /// <summary>As voltas inteiras de uma sessão, ou nulo se ela não existe. O id nunca sai da pasta.</summary>
        public static string Session(string dir, string id)
        {
            if (dir == null || string.IsNullOrEmpty(id)) return null;
            foreach (char ch in id) if (!char.IsLetterOrDigit(ch) && ch != '_' && ch != '-') return null;
            string f = Path.Combine(dir, id + ".jsonl");
            if (!File.Exists(f)) return null;
            StringBuilder sb = new StringBuilder("["); bool head = true;
            foreach (string l in Lines(f))
            {
                if (head) { head = false; continue; }
                if (sb.Length > 1) sb.Append(',');
                sb.Append(l);
            }
            return sb.Append(']').ToString();
        }
    }
}
