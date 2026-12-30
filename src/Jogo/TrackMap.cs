using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>
    /// Traçado da pista aprendido pelas posições dos carros e salvo por pista em "mapas" (600 pontos x;z). Chamado pelo App.Tick; quem usa é a corrida
    /// de exemplo da prévia do painel (DemoTrack), que só lê. O widget que desenhava o mapa saiu na v5.9.2.
    /// </summary>
    public sealed class TrackMap
    {
        const int N = 600;
        readonly string dir;
        string key;
        float[] xs = new float[N], zs = new float[N];
        bool[] has = new bool[N];
        int filled, savedFilled;
        double lastSave;
        bool saved;

        public TrackMap(string dir) { this.dir = dir; }

        internal static string FileName(string k)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char ch in k) sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return sb.ToString() + ".txt";
        }

        void Reset(string k)
        {
            key = k; filled = 0; savedFilled = 0; saved = false;
            for (int i = 0; i < N; i++) has[i] = false;
            try
            {
                string f = Path.Combine(dir, FileName(k));
                if (!File.Exists(f)) return;
                string[] lines = File.ReadAllLines(f);
                for (int i = 0; i < Math.Min(N, lines.Length); i++)
                {
                    string[] p = lines[i].Split(';');
                    float x, z;
                    if (p.Length == 2 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) &&
                        float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    { xs[i] = x; zs[i] = z; has[i] = true; filled++; }
                }
                saved = filled > N * 0.95f; savedFilled = filled;
            }
            catch { }
        }

        /// <summary>Só com os dados do jogo, nunca com os da corrida de exemplo.</summary>
        public void Update(SharedMemory d, double now)
        {
            float len = d.mTrackLength;
            if (len < 200) return;
            string k = d.Track() + "|" + ((int)Math.Round(len)).ToString(CultureInfo.InvariantCulture);
            if (k != key) Reset(k);
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < n; i++)
            {
                ParticipantInfo p = d.mParticipantInfo[i];
                if (!p.mIsActive || d.mPitModes[i] != SM.PIT_NONE || p.mWorldPosition == null) continue;
                float dist = p.mCurrentLapDistance;
                if (dist <= 0 || dist >= len) continue;
                int idx = (int)(dist / len * N);
                if (idx < 0 || idx >= N || has[idx]) continue;
                xs[idx] = p.mWorldPosition[0]; zs[idx] = p.mWorldPosition[2]; has[idx] = true; filled++;
            }
            // salva aos 95% e depois de novo a cada 1% a mais (no máximo a cada 30 s): os buracos vão se fechando
            if (filled > N * 0.95f && (!saved || (filled >= savedFilled + N / 100 && now - lastSave > 30) || (filled == N && savedFilled < N)))
            { Save(); lastSave = now; }
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < N; i++)
                    sb.AppendLine(has[i] ? xs[i].ToString("0.##", CultureInfo.InvariantCulture) + ";" + zs[i].ToString("0.##", CultureInfo.InvariantCulture) : "-");
                File.WriteAllText(Path.Combine(dir, FileName(key)), sb.ToString());
                saved = true; savedFilled = filled;
            }
            catch { }
        }
    }
}
