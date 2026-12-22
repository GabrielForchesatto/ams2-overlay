using System;
using System.Collections.Generic;
using System.Globalization;

namespace AMS2Overlay
{
    /// <summary>
    /// v5.2: os 3 setores e a volta de cada carro, para o Piloto em foco (tela e OBS).
    /// - Setor fechado: o tempo do jogo (mCurrentSectorXTimes do carro) assim que o valor muda; se o jogo não mudar em
    ///   1,5 s, vale o que o overlay mediu (hora da troca de setor). Volta: mLastLapTimes do mesmo jeito.
    /// - Tempo correndo (setor e volta): o jogo não publica para cada carro; o overlay conta desde a troca de setor ou
    ///   desde a linha. Antes da primeira troca vista (overlay aberto no meio do setor) fica com traço.
    /// - Ao cruzar a linha, a volta que acabou fica 4 s na tela; depois começa a nova.
    /// </summary>
    public sealed class SectorClock
    {
        public const double HOLD = 4, WAIT = 1.5;

        sealed class Lap { public readonly float[] S = { -1, -1, -1 }; public float L = -1; }

        sealed class Pend { public Lap Lap; public int Idx; public float Start, Measured; public double T; } // Idx 3 = volta

        sealed class Car
        {
            public string Name;
            public int Sec = -1;
            public double SecStart = double.NaN, LapStart = double.NaN, HoldUntil = -1;
            public Lap Cur = new Lap(), Prev;
            public readonly float[] GameAtStart = { -1, -1, -1 }; // valor do jogo quando o setor começou
            public float LastAtStart = -1;                         // mLastLapTimes quando a volta começou
            public readonly List<Pend> Pending = new List<Pend>();
            /// <summary>v5.5: S1 + S2 da melhor volta que o overlay viu (e o tempo dela), para o alerta de volta melhor.</summary>
            public float BestSplit = -1, BestSplitLap = -1;
        }

        /// <summary>v5.5: piloto em volta melhor no setor 3 (treino e classificação).</summary>
        public sealed class Improve
        {
            public int I, Target;           // Target: posição se fizer o S3 igual ao melhor S3 dele (0 = sem previsão)
            public float Partial, Gain, VsP1; // Gain e VsP1 negativos = mais rápido
            public bool HasP1, Pole, Leader;  // Pole: parcial mais rápido que o do P1; Leader: ele já é o P1
        }

        readonly Car[] cars = new Car[SM.MAX];

        public void Reset() { for (int i = 0; i < cars.Length; i++) cars[i] = null; }

        static float Game(SharedMemory d, int i, int s)
        {
            float[] a = s == 0 ? d.mCurrentSector1Times : (s == 1 ? d.mCurrentSector2Times : d.mCurrentSector3Times);
            return a != null && i < a.Length ? a[i] : -1;
        }

        public void Update(SharedMemory d, double now, List<int> order, string[] names)
        {
            foreach (int i in order)
            {
                int sec = d.mParticipantInfo[i].mCurrentSector;
                if (sec < 0 || sec > 2) continue;
                Car c = cars[i];
                if (c == null || c.Name != names[i])
                {
                    c = cars[i] = new Car { Name = names[i], Sec = sec };
                    for (int s = 0; s < 3; s++) c.GameAtStart[s] = Game(d, i, s);
                    c.LastAtStart = d.mLastLapTimes[i];
                    continue;
                }
                if (sec != c.Sec)
                {
                    int done = c.Sec;
                    bool next = sec == (done + 1) % 3;
                    if (next)
                    {
                        float measured = double.IsNaN(c.SecStart) ? -1 : (float)(now - c.SecStart);
                        c.Pending.Add(new Pend { Lap = c.Cur, Idx = done, Start = c.GameAtStart[done], Measured = measured, T = now });
                        if (done == 2)
                        {
                            // cruzou a linha: a volta que acabou fica na tela por 4 s
                            float lapMeasured = double.IsNaN(c.LapStart) ? -1 : (float)(now - c.LapStart);
                            c.Pending.Add(new Pend { Lap = c.Cur, Idx = 3, Start = c.LastAtStart, Measured = lapMeasured, T = now });
                            c.Prev = c.Cur; c.Cur = new Lap(); c.HoldUntil = now + HOLD;
                            c.LapStart = now; c.LastAtStart = d.mLastLapTimes[i];
                        }
                    }
                    else
                    {
                        // pulo de setor (volta para a garagem, reinício): esquece a volta
                        c.Cur = new Lap(); c.Prev = null; c.HoldUntil = -1; c.LapStart = double.NaN; c.Pending.Clear();
                    }
                    c.SecStart = next ? now : double.NaN;
                    c.GameAtStart[sec] = Game(d, i, sec);
                    c.Sec = sec;
                }
                // tempos fechados: o do jogo quando muda; senão, depois de 1,5 s, o medido
                for (int k = c.Pending.Count - 1; k >= 0; k--)
                {
                    Pend p = c.Pending[k];
                    float g = p.Idx == 3 ? d.mLastLapTimes[i] : Game(d, i, p.Idx);
                    float v = -2;
                    if (g > 0 && Math.Abs(g - p.Start) > 0.0005f) v = g;
                    else if (now - p.T > WAIT) v = p.Measured;
                    if (v == -2) continue;
                    if (p.Idx == 3) p.Lap.L = v; else p.Lap.S[p.Idx] = v;
                    c.Pending.RemoveAt(k);
                }
                // v5.5: a última volta fechada é a melhor do piloto? Guarda o S1 + S2 dela
                Lap last = c.Prev;
                if (last != null && last.L > 0 && last.S[0] > 0 && last.S[1] > 0 && Math.Abs(last.L - c.BestSplitLap) > 0.0005f)
                {
                    float fb = d.mFastestLapTimes[i];
                    if (fb > 0 && Math.Abs(fb - last.L) < 0.0005f) { c.BestSplit = last.S[0] + last.S[1]; c.BestSplitLap = last.L; }
                }
            }
        }

        /// <summary>S1 + S2 de referência do piloto: o da melhor volta vista; sem ela, a soma dos melhores S1 e S2 dele.</summary>
        float RefSplit(SharedMemory d, int i)
        {
            Car c = cars[i];
            if (c != null && c.BestSplit > 0 && Math.Abs(c.BestSplitLap - d.mFastestLapTimes[i]) < 0.0005f) return c.BestSplit;
            float a = d.mFastestSector1Times[i], b = d.mFastestSector2Times[i];
            return a > 0 && b > 0 ? a + b : -1;
        }

        /// <summary>
        /// v5.5: quem entrou no setor 3 com o S1 + S2 desta volta mais rápido que o da melhor volta dele. Entre vários, o que
        /// pode subir mais posições (empate: o que ganha mais tempo). Nulo se ninguém (ou se é corrida).
        /// </summary>
        public Improve Improving(SharedMemory d, List<int> order, bool race)
        {
            if (race || order.Count == 0) return null;
            int p1 = order[0];
            float p1Split = RefSplit(d, p1);
            Improve best = null; int bestGain = int.MinValue;
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k];
                Car c = cars[i];
                if (c == null || c.Sec != 2 || c.Cur.S[0] <= 0 || c.Cur.S[1] <= 0) continue;
                if (d.mPitModes[i] != SM.PIT_NONE) continue;
                float partial = c.Cur.S[0] + c.Cur.S[1], mine = RefSplit(d, i);
                if (mine <= 0 || partial >= mine - 0.0005f) continue;
                Improve r = new Improve { I = i, Partial = partial, Gain = partial - mine, Leader = i == p1 };
                if (p1Split > 0 && i != p1) { r.HasP1 = true; r.VsP1 = partial - p1Split; r.Pole = r.VsP1 < -0.0005f; }
                float s3 = d.mFastestSector3Times[i];
                if (s3 > 0)
                {
                    float proj = partial + s3;
                    int pos = 1;
                    foreach (int j in order) { if (j == i) continue; float b = d.mFastestLapTimes[j]; if (b > 0 && b < proj) pos++; }
                    r.Target = pos;
                    if (pos == 1 && !r.Leader) r.Pole = true;
                }
                int cur = k + 1;
                int gain = r.Target > 0 ? cur - r.Target : 0;
                if (best == null || gain > bestGain || (gain == bestGain && r.Gain < best.Gain)) { best = r; bestGain = gain; }
            }
            return best;
        }

        /// <summary>Os 4 quadros (S1, S2, S3, VOLTA) do carro i: texto, cor ("roxo", "verde", "amarelo" ou "") e qual está correndo.</summary>
        public BSectors Get(SharedMemory d, int i, double now, List<int> order, bool race = false)
        {
            Car c = i >= 0 && i < cars.Length ? cars[i] : null;
            if (c == null) return null;
            BSectors r = new BSectors();
            bool hold = c.Prev != null && now < c.HoldUntil;
            Lap lap = hold ? c.Prev : c.Cur;
            for (int s = 0; s < 3; s++)
            {
                float v = lap.S[s];
                if (v > 0) { r.T[s] = Sec(v); r.Cor[s] = Color(v, d.mFastestSector1Times, d.mFastestSector2Times, d.mFastestSector3Times, s, i, order); }
                else if (!hold && s == c.Sec) { r.T[s] = double.IsNaN(c.SecStart) ? "–" : Run(now - c.SecStart, false); r.Atual = s; }
                else r.T[s] = "–";
            }
            // volta correndo (v5.3): setores já fechados (tempo do jogo) + o setor atual; sem eles, desde a linha
            double sum = 0; bool known = !double.IsNaN(c.SecStart);
            for (int s = 0; s < c.Sec && known; s++) { if (lap.S[s] > 0) sum += lap.S[s]; else known = false; }
            if (lap.L > 0) { r.T[3] = Theme.LapTime(lap.L); r.Cor[3] = LapColor(lap.L, d, i, order); }
            else if (!hold && known) r.T[3] = Run(sum + now - c.SecStart, true);
            else if (!hold && !double.IsNaN(c.LapStart)) r.T[3] = Run(now - c.LapStart, true);
            else r.T[3] = "–";
            // v5.5: diferença para o líder embaixo de cada tempo fechado (corrida: o tempo mais recente do líder; treino e
            // classificação: o melhor do líder). Sem referência, ou com o próprio líder em foco: traço.
            int leader = order.Count > 0 ? order[0] : -1;
            if (leader >= 0 && leader != i)
            {
                for (int s = 0; s < 4; s++)
                {
                    float v = s < 3 ? lap.S[s] : lap.L;
                    if (v <= 0) continue;
                    float refT = LeaderRef(d, leader, s, race);
                    if (refT <= 0) continue;
                    double dv = Math.Round(v - refT, 3);
                    r.Dif[s] = (dv >= 0 ? "+" : "-") + Math.Abs(dv).ToString("0.000", CI);
                    r.DifTipo[s] = dv > 0 ? "mais" : (dv < 0 ? "menos" : "igual");
                }
            }
            return r;
        }

        /// <summary>Tempo do líder para comparar: na corrida, o mais recente (desta volta ou da anterior); fora dela, o melhor.</summary>
        float LeaderRef(SharedMemory d, int leader, int s, bool race)
        {
            if (!race)
            {
                if (s == 3) return d.mFastestLapTimes[leader];
                float[] f = s == 0 ? d.mFastestSector1Times : (s == 1 ? d.mFastestSector2Times : d.mFastestSector3Times);
                return f != null ? f[leader] : -1;
            }
            if (s == 3) return d.mLastLapTimes[leader];
            Car c = cars[leader];
            if (c != null)
            {
                if (c.Cur.S[s] > 0) return c.Cur.S[s];
                if (c.Prev != null && c.Prev.S[s] > 0) return c.Prev.S[s];
            }
            return Game(d, leader, s); // overlay aberto no meio da volta: o último do jogo
        }

        static readonly CultureInfo CI = CultureInfo.InvariantCulture;

        /// <summary>Setor fechado: "28.412" (ou "1:02.345" acima de um minuto).</summary>
        public static string Sec(double t) { return t < 60 ? t.ToString("0.000", CI) : Theme.LapTime((float)t); }

        /// <summary>Tempo correndo, com décimos: "19.4" no setor; "0:47.8" na volta e em setor acima de 1 min.</summary>
        static string Run(double t, bool lap)
        {
            if (t < 0) t = 0;
            int m = (int)(t / 60); double s = Math.Floor((t - m * 60) * 10) / 10;
            return m > 0 || lap ? m + ":" + s.ToString("00.0", CI) : s.ToString("0.0", CI);
        }

        static string Color(float v, float[] f1, float[] f2, float[] f3, int s, int i, List<int> order)
        {
            float[] f = s == 0 ? f1 : (s == 1 ? f2 : f3);
            if (f == null) return "";
            float best = -1;
            foreach (int j in order) if (f[j] > 0 && (best < 0 || f[j] < best)) best = f[j];
            if (best > 0 && v <= best + 0.0005f) return "roxo";
            if (f[i] > 0 && v <= f[i] + 0.0005f) return "verde";
            return f[i] > 0 ? "amarelo" : "";
        }

        static string LapColor(float v, SharedMemory d, int i, List<int> order)
        {
            float best = -1;
            foreach (int j in order) { float b = d.mFastestLapTimes[j]; if (b > 0 && (best < 0 || b < best)) best = b; }
            float pb = d.mFastestLapTimes[i];
            if (best > 0 && v <= best + 0.0005f) return "roxo";
            if (pb > 0 && v <= pb + 0.0005f) return "verde";
            return pb > 0 ? "amarelo" : "";
        }
    }
}
