using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading;

namespace AMS2Overlay
{
    /// <summary>Traçado da pista aprendido pelas posições dos carros (salvo por pista em "mapas").</summary>
    public sealed class TrackMap
    {
        const int N = 600;
        readonly string dir;
        string key;
        float[] xs = new float[N], zs = new float[N];
        bool[] has = new bool[N];
        int filled, savedFilled;
        double lastSave;
        // extensão das posições dos carros vistas na pista: entra no enquadramento enquanto o traçado não está completo,
        // para nenhum carro ser desenhado fora do quadro (v2.6)
        float exMinX = float.MaxValue, exMaxX = float.MinValue, exMinZ = float.MaxValue, exMaxZ = float.MinValue;
        bool saved, dirty, persist;
        double lastBuild;
        float minX, maxX, minZ, maxZ, scale = 1, offX, offY;
        public int Version { get; private set; }
        public string Json = "{\"versao\":0,\"pontos\":[]}";
        /// <summary>Traçado normalizado (0..1) para o mapa nativo; Largura/Altura = extensão usada dentro do quadrado.</summary>
        public System.Drawing.PointF[] Points = new System.Drawing.PointF[0];
        /// <summary>Trechos contínuos do traçado (normalizados). Buracos de até 3 pontos são ligados; maiores ficam abertos.</summary>
        public System.Drawing.PointF[][] Segments = new System.Drawing.PointF[0][];
        /// <summary>Retângulo usado (normalizado): de (OffX, OffY) com Largura x Altura.</summary>
        public float OffX { get { return offX; } }
        public float OffY { get { return offY; } }
        public float Largura = 1, Altura = 1;
        public float Complete { get { return filled / (float)N; } }

        public TrackMap(string dir) { this.dir = dir; }

        internal static string FileName(string k)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char ch in k) sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return sb.ToString() + ".txt";
        }

        void Reset(string k, string fileKey, string track)
        {
            key = k; filled = 0; savedFilled = 0; saved = false; dirty = true;
            exMinX = exMinZ = float.MaxValue; exMaxX = exMaxZ = float.MinValue;
            for (int i = 0; i < N; i++) has[i] = false;
            try
            {
                // a demonstração também carrega o mapa aprendido da pista (só não grava por cima dele)
                string f = Path.Combine(dir, FileName(fileKey));
                if (File.Exists(f))
                {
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
            }
            catch { }
            Track = track;
            Build();
        }

        public string Track = "";

        /// <summary>
        /// demo = corrida da demonstração: carrega o mapa salvo da pista dela (se houver), mas nunca salva. Assim a
        /// demonstração na pista da etapa mostra o traçado real, e a pista inventada nunca vira arquivo.
        /// </summary>
        public void Update(SharedMemory d, double now, bool demo)
        {
            float len = d.mTrackLength;
            if (len < 200) return;
            string real = d.Track() + "|" + ((int)Math.Round(len)).ToString(CultureInfo.InvariantCulture);
            string k = (demo ? "demo|" : "") + real;
            if (k != key) { persist = !demo; Reset(k, real, d.TrackName()); }
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < n; i++)
            {
                ParticipantInfo p = d.mParticipantInfo[i];
                if (!p.mIsActive || d.mPitModes[i] != SM.PIT_NONE || p.mWorldPosition == null) continue;
                float wx = p.mWorldPosition[0], wz = p.mWorldPosition[2];
                if (wx != 0 || wz != 0)
                {
                    bool grew = false;
                    if (wx < exMinX) { exMinX = wx; grew = true; }
                    if (wx > exMaxX) { exMaxX = wx; grew = true; }
                    if (wz < exMinZ) { exMinZ = wz; grew = true; }
                    if (wz > exMaxZ) { exMaxZ = wz; grew = true; }
                    if (grew && filled < N * 0.99f) dirty = true;
                }
                float dist = p.mCurrentLapDistance;
                if (dist <= 0 || dist >= len) continue;
                int idx = (int)(dist / len * N);
                if (idx < 0 || idx >= N || has[idx]) continue;
                xs[idx] = p.mWorldPosition[0]; zs[idx] = p.mWorldPosition[2]; has[idx] = true; filled++; dirty = true;
            }
            if (dirty && (now - lastBuild > 2 || filled == N)) { Build(); lastBuild = now; }
            // salva aos 95% e depois de novo a cada 1% a mais (no máximo a cada 30 s): os buracos vão se fechando
            if (persist && filled > N * 0.95f && (!saved || (filled >= savedFilled + N / 100 && now - lastSave > 30) || (filled == N && savedFilled < N)))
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

        void Build()
        {
            dirty = false;
            minX = minZ = float.MaxValue; maxX = maxZ = float.MinValue;
            for (int i = 0; i < N; i++)
                if (has[i]) { minX = Math.Min(minX, xs[i]); maxX = Math.Max(maxX, xs[i]); minZ = Math.Min(minZ, zs[i]); maxZ = Math.Max(maxZ, zs[i]); }
            if (filled < N * 0.99f && exMaxX >= exMinX)
            { minX = Math.Min(minX, exMinX); maxX = Math.Max(maxX, exMaxX); minZ = Math.Min(minZ, exMinZ); maxZ = Math.Max(maxZ, exMaxZ); }
            Version++;
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"versao\":").Append(Version).Append(",\"pista\":").Append(J.Q(Track)).Append(",\"completo\":").Append(J.F(Complete, "0.00"));
            if (filled < 2) { scale = 0; Points = new System.Drawing.PointF[0]; Segments = new System.Drawing.PointF[0][]; sb.Append(",\"pontos\":[]}"); Json = sb.ToString(); return; }
            float w = Math.Max(1, maxX - minX), h = Math.Max(1, maxZ - minZ);
            scale = 1f / Math.Max(w, h);
            offX = (1 - w * scale) / 2; offY = (1 - h * scale) / 2;
            Largura = w * scale; Altura = h * scale;
            List<System.Drawing.PointF> pts = new List<System.Drawing.PointF>(N);
            sb.Append(",\"largura\":").Append(J.F(w * scale, "0.000")).Append(",\"altura\":").Append(J.F(h * scale, "0.000")).Append(",\"pontos\":[");
            bool first = true;
            for (int i = 0; i < N; i++)
            {
                if (!has[i]) continue;
                float nx, ny; Norm(xs[i], zs[i], out nx, out ny);
                if (!first) sb.Append(',');
                first = false;
                sb.Append('[').Append(J.F(nx, "0.0000")).Append(',').Append(J.F(ny, "0.0000")).Append(']');
                pts.Add(new System.Drawing.PointF(nx, ny));
            }
            sb.Append("]}");
            Json = sb.ToString();
            Points = pts.ToArray();
            Segments = BuildSegments();
        }

        /// <summary>Trechos contínuos: um buraco de mais de 3 pontos (cerca de 0,5% da volta) quebra a linha.</summary>
        System.Drawing.PointF[][] BuildSegments()
        {
            List<System.Drawing.PointF[]> segs = new List<System.Drawing.PointF[]>();
            List<System.Drawing.PointF> cur = new List<System.Drawing.PointF>();
            int gap = 0;
            for (int i = 0; i < N; i++)
            {
                if (!has[i]) { gap++; continue; }
                if (gap > 3 && cur.Count > 0) { if (cur.Count > 1) segs.Add(cur.ToArray()); cur = new List<System.Drawing.PointF>(); }
                gap = 0;
                float nx, ny; Norm(xs[i], zs[i], out nx, out ny);
                cur.Add(new System.Drawing.PointF(nx, ny));
            }
            // fecha a volta: o fim encosta no começo quando o buraco entre eles é pequeno
            int lead = 0; while (lead < N && !has[lead]) lead++;
            if (segs.Count > 0 && cur.Count > 0 && gap + lead <= 3) { cur.AddRange(segs[0]); segs[0] = cur.ToArray(); }
            else if (cur.Count > 1) segs.Add(cur.ToArray());
            if (segs.Count == 1 && filled > N * 0.95f && gap + lead <= 3) { List<System.Drawing.PointF> loop = new List<System.Drawing.PointF>(segs[0]); loop.Add(segs[0][0]); segs[0] = loop.ToArray(); }
            return segs.ToArray();
        }

        /// <summary>Converte coordenada do mundo para 0..1 (quadrado), com o "para frente" do jogo para cima.</summary>
        public bool Norm(float x, float z, out float nx, out float ny)
        {
            nx = ny = 0;
            if (scale <= 0) return false;
            nx = offX + (x - minX) * scale;
            ny = offY + (maxZ - z) * scale;
            return true;
        }
    }
}
