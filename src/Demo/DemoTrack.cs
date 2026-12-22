using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>
    /// Pista real para a demonstração: local e traçado como o jogo publica, comprimento e o traçado aprendido (mapas\,
    /// 600 pontos x;z ao longo da volta). Calcula também a velocidade ao longo da volta pela curvatura do traçado.
    /// </summary>
    public sealed class DemoTrack
    {
        public string Location = "", Variation = "";
        public float Length;
        float[] x = new float[0], z = new float[0], speed = new float[0];

        /// <summary>Tempo de volta do perfil de velocidade (s), já no ritmo pedido se houver.</summary>
        public double LapTime { get; private set; }

        /// <summary>Lê o mapa salvo da pista e preenche as falhas. Nulo se a pista ainda não tem mapa bom.</summary>
        /// <param name="targetLap">Melhor volta vista nessa pista com a categoria (s); 0 = ritmo estimado pela física.</param>
        public static DemoTrack Load(string mapDir, string location, string variation, float length, float targetLap = 0)
        {
            try
            {
                if (string.IsNullOrEmpty(location) || length < 200) return null;
                variation = variation ?? "";
                string track = variation.Length > 0 ? location + " " + variation : location;
                string file = Path.Combine(mapDir, TrackMap.FileName(track + "|" + ((int)Math.Round(length)).ToString(CultureInfo.InvariantCulture)));
                if (!File.Exists(file)) return null;
                string[] lines = File.ReadAllLines(file);
                int n = lines.Length;
                if (n < 100) return null;
                float[] xs = new float[n], zs = new float[n];
                List<int> known = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    string[] p = lines[i].Split(';');
                    float a, b;
                    if (p.Length == 2 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a) &&
                        float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { xs[i] = a; zs[i] = b; known.Add(i); }
                }
                if (known.Count < n * 0.8) return null;
                // falhas: reta entre os vizinhos conhecidos (dando a volta no fim da lista)
                for (int k = 0; k < known.Count; k++)
                {
                    int a = known[k], b = known[(k + 1) % known.Count], gap = ((b - a) % n + n) % n;
                    for (int j = 1; j < gap; j++)
                    {
                        float f = j / (float)gap; int i = (a + j) % n;
                        xs[i] = xs[a] + (xs[b] - xs[a]) * f; zs[i] = zs[a] + (zs[b] - zs[a]) * f;
                    }
                }
                DemoTrack t = new DemoTrack { Location = location, Variation = variation, Length = length, x = xs, z = zs };
                t.BuildSpeed(targetLap);
                return t;
            }
            catch { return null; }
        }

        /// <summary>
        /// Velocidade (m/s) ao longo da volta: limitada pela curvatura (~1,2 g), com aceleração que cai com a velocidade
        /// (arrasto) e frenagem ~1,1 g. Com targetLap, a curva inteira é escalada para dar essa volta (ritmo da categoria).
        /// </summary>
        void BuildSpeed(float targetLap)
        {
            int n = x.Length;
            double[] sx = new double[n], sz = new double[n];
            for (int i = 0; i < n; i++) // suaviza: os pontos aprendidos têm alguns metros de ruído
            {
                double ax = 0, az = 0;
                for (int j = -2; j <= 2; j++) { int k = ((i + j) % n + n) % n; ax += x[k]; az += z[k]; }
                sx[i] = ax / 5; sz[i] = az / 5;
            }
            double seg = Length / n;
            double[] v = new double[n];
            for (int i = 0; i < n; i++)
            {
                int a = ((i - 3) % n + n) % n, b = (i + 3) % n;
                double h1 = Math.Atan2(sz[i] - sz[a], sx[i] - sx[a]), h2 = Math.Atan2(sz[b] - sz[i], sx[b] - sx[i]);
                double k = Math.Abs(Math.IEEERemainder(h2 - h1, 2 * Math.PI)) / (6 * seg); // curvatura (1/m)
                v[i] = Math.Min(66, Math.Sqrt(11.5 / Math.Max(k, 1e-6)));                  // até ~240 km/h
            }
            for (int i = 0; i < 2 * n; i++)
            {
                int c = i % n, p = (c - 1 + n) % n;
                double acc = 6.5 * Math.Max(0.05, 1 - (v[p] / 68) * (v[p] / 68));
                v[c] = Math.Min(v[c], Math.Sqrt(v[p] * v[p] + 2 * acc * seg));
            }
            for (int i = 2 * n - 1; i >= 0; i--) { int c = i % n, q = (c + 1) % n; v[c] = Math.Min(v[c], Math.Sqrt(v[q] * v[q] + 2 * 11 * seg)); }
            double lap = 0;
            for (int i = 0; i < n; i++) lap += seg / v[i];
            double scale = targetLap > 20 ? lap / targetLap : 1;
            speed = new float[n];
            for (int i = 0; i < n; i++) speed[i] = (float)(v[i] * scale);
            LapTime = lap / scale;
        }

        void Index(double dist, out int i0, out int i1, out double f)
        {
            int n = x.Length;
            double u = ((dist / Length) % 1 + 1) % 1 * n - 0.5, fl = Math.Floor(u);
            f = u - fl;
            i0 = (((int)fl % n) + n) % n; i1 = (i0 + 1) % n;
        }

        /// <summary>Posição no mundo (x, z) a uma distância da linha de chegada.</summary>
        public void At(double dist, out double px, out double pz)
        {
            int i0, i1; double f; Index(dist, out i0, out i1, out f);
            px = x[i0] + (x[i1] - x[i0]) * f; pz = z[i0] + (z[i1] - z[i0]) * f;
        }

        /// <summary>Velocidade de referência (m/s) naquele ponto da volta.</summary>
        public double Speed(double dist)
        {
            int i0, i1; double f; Index(dist, out i0, out i1, out f);
            return speed[i0] + (speed[i1] - speed[i0]) * f;
        }
    }
}
