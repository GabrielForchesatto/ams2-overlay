using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>Dados derivados: gaps reais por pontos de passagem, delta para a melhor volta, consumo.</summary>
    public sealed class Tracker
    {
        public double Clock;          // tempo de sessão acumulado (s)
        public string SessionKey = "";
        /// <summary>Punições de todos os pilotos na sessão (v2.4); o relógio é o mesmo Clock deste Tracker.</summary>
        public readonly PenaltyTracker Pen = new PenaltyTracker();
        public float TrackLen;
        int ncp;                      // número de pontos de passagem (a cada ~10 m)
        float step;
        double[][] passTime;
        bool[] carInit = new bool[SM.MAX];
        string[] carName = new string[SM.MAX];
        double[] unwrapped = new double[SM.MAX];
        float[] lastDist = new float[SM.MAX];
        long[] lastCp = new long[SM.MAX];

        // volta do jogador
        float[] curProfile, bestProfile, pendingProfile;
        public float BestProfileTime = -1;
        bool curInvalid, pendingInvalid, pendingPit, curPit;
        bool curOut, prevInPit;   // v4.5: saiu do box nesta volta
        /// <summary>v4.5: volta de saída do box: saiu do pit lane ou da garagem nesta volta, ou está saindo agora.</summary>
        public bool OutLap;
        double pendingSince = -1;
        float prevCurTime = -1, prevLastLap = -1;
        public double Delta; public bool HasDelta;
        int lastPlayer = -1;

        // combustível e voltas
        float lapStartFuel = -1;
        bool lapWhole;                      // a volta atual foi vista desde o começo (só ela entra na média)
        float partFuel = -1, partDist;      // v3.6: medição parcial desde o começo da volta ou da saída do box
        float nowFuel, nowDist;
        /// <summary>Consumo lembrado desta pista e carro (sessão anterior), ou -1.</summary>
        public float RememberedFuel = -1;
        public readonly List<float> FuelPerLap = new List<float>();
        public readonly List<float> LapTimes = new List<float>();
        public string DeltaDir;
        public string Status = "";

        public Tracker(string deltaDir) { DeltaDir = deltaDir; }

        /// <summary>
        /// v5.3: carro da câmera (o mCarName do jogo segue a câmera). Só o que é do carro em foco (delta, combustível, voltas)
        /// zera quando ele muda; a sessão (gaps, punições, paradas, grid, setores da TV) continua. Antes da 5.3 o carro fazia
        /// parte da SessionKey, e trocar a câmera para outro modelo zerava a sessão inteira (relato de um usuário em 05/12).
        /// </summary>
        public string CarKey = "";

        void Reset(SharedMemory d, string key)
        {
            SessionKey = key;
            TrackLen = Math.Max(500f, d.mTrackLength);
            ncp = (int)Math.Max(100, Math.Min(2500, TrackLen / 10f));
            step = TrackLen / ncp;
            passTime = new double[SM.MAX][];
            for (int i = 0; i < SM.MAX; i++)
            {
                passTime[i] = new double[ncp];
                for (int k = 0; k < ncp; k++) passTime[i][k] = -1;
                carInit[i] = false; carName[i] = null;
            }
            ResetCar(d, CarKeyOf(d));
        }

        static string CarKeyOf(SharedMemory d) { return SM.Str(d.mCarName); }

        /// <summary>Zera só o que é do carro da câmera: perfil do delta, melhor volta guardada, consumo e tempos de volta.</summary>
        void ResetCar(SharedMemory d, string carKey)
        {
            CarKey = carKey;
            curProfile = NewProfile(); bestProfile = null; pendingProfile = null;
            BestProfileTime = -1; curInvalid = false; pendingSince = -1;
            prevCurTime = -1; prevLastLap = d.mLastLapTime;
            lapStartFuel = -1; FuelPerLap.Clear(); LapTimes.Clear(); partFuel = -1; lapWhole = false;
            RememberedFuel = LoadFuel(d);
            Delta = 0; HasDelta = false;
            LoadBest(d);
        }

        float[] NewProfile()
        {
            float[] p = new float[ncp];
            for (int k = 0; k < ncp; k++) p[k] = -1;
            return p;
        }

        public void Update(SharedMemory d, double dt, bool fresh)
        {
            if (d.mTrackLength < 100 || d.mNumParticipants <= 0) return;
            string key = d.Track() + "|" + d.mSessionState;
            if (key != SessionKey || passTime == null || Math.Abs(d.mTrackLength - TrackLen) > 1) Reset(d, key);
            else if (CarKeyOf(d) != CarKey) ResetCar(d, CarKeyOf(d));
            if (!fresh) return;
            if (d.mGameState == SM.GAME_INGAME_PLAYING || d.mGameState == SM.GAME_INGAME_INMENU_TIME_TICKING)
                Clock += Math.Min(dt, 0.5);
            else return;
            Pen.Update(d, SessionKey, Clock);

            int n = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < n; i++)
            {
                ParticipantInfo p = d.mParticipantInfo[i];
                if (!p.mIsActive) { carInit[i] = false; continue; }
                string nm = SM.Str(p.mName);
                float dist = p.mCurrentLapDistance;
                if (!carInit[i] || carName[i] != nm)
                {
                    carInit[i] = true; carName[i] = nm;
                    unwrapped[i] = p.mLapsCompleted * (double)TrackLen + dist;
                    lastDist[i] = dist;
                    lastCp[i] = (long)Math.Floor(unwrapped[i] / step);
                    for (int k = 0; k < ncp; k++) passTime[i][k] = -1;
                    continue;
                }
                double delta = dist - lastDist[i];
                if (delta < -TrackLen / 2) delta += TrackLen;
                else if (delta > TrackLen / 2) delta -= TrackLen;
                lastDist[i] = dist;
                unwrapped[i] += delta;
                long cp = (long)Math.Floor(unwrapped[i] / step);
                long from = lastCp[i];
                if (cp > from && cp - from < 80)
                {
                    for (long k = from + 1; k <= cp; k++)
                    {
                        double frac = (double)(k - from) / (cp - from);
                        int idx = (int)(((k % ncp) + ncp) % ncp);
                        double tm = Clock - dt * (1 - frac);
                        passTime[i][idx] = tm;
                        if (i == d.Player && d.mCurrentTime >= 0) curProfile[idx] = d.mCurrentTime - (float)(dt * (1 - frac));
                    }
                }
                lastCp[i] = cp;
            }
            UpdatePlayer(d);
        }

        void UpdatePlayer(SharedMemory d)
        {
            int p = d.Player;
            if (p < 0) return;
            if (p != lastPlayer) { lastPlayer = p; curProfile = NewProfile(); prevCurTime = -1; lapStartFuel = -1; partFuel = -1; }
            float fuelL = d.mFuelLevel * d.mFuelCapacity;
            float ct = d.mCurrentTime;
            float pdist = d.mParticipantInfo[p].mCurrentLapDistance;
            // começo da medição: a volta só é "inteira" se o overlay a viu desde a largada ou da linha (relógio da volta < 3 s)
            if (lapStartFuel < 0 || fuelL > lapStartFuel + 0.3f) { lapStartFuel = fuelL; lapWhole = ct < 3; } // reabastecimento
            if (d.mLapInvalidated) curInvalid = true;
            bool inPit = d.mPitMode != SM.PIT_NONE;
            if (inPit) curPit = true;
            if (prevInPit && !inPit) curOut = true;
            prevInPit = inPit;
            // medição parcial (v3.6): no box não mede; ao sair dele, começa dali
            if (inPit || (partFuel >= 0 && fuelL > partFuel + 0.3f)) partFuel = -1;
            else if (partFuel < 0) { partFuel = fuelL; partDist = pdist; }
            nowFuel = fuelL; nowDist = pdist;

            bool newLap = prevCurTime > 5 && ct >= 0 && ct < prevCurTime - 2;
            if (newLap)
            {
                pendingProfile = curProfile; pendingInvalid = curInvalid; pendingPit = curPit;
                pendingSince = Clock;
                float used = lapStartFuel - fuelL;
                if (lapWhole && !curPit && used > 0.05f && used < d.mFuelCapacity * 0.5f) { Push(FuelPerLap, used, 6); SaveFuel(d); }
                lapStartFuel = fuelL; lapWhole = true;
                if (!inPit) { partFuel = fuelL; partDist = Math.Min(pdist, 0.02f * TrackLen); }
                curProfile = NewProfile(); curInvalid = d.mLapInvalidated; curPit = d.mPitMode != SM.PIT_NONE; curOut = false;
            }
            prevCurTime = ct;
            OutLap = curOut || d.mPitMode == SM.PIT_DRIVING_OUT || d.mPitMode == SM.PIT_DRIVING_OUT_GARAGE;

            // fecha a volta quando o jogo publicar o tempo oficial (ou após 3 s)
            if (pendingProfile != null && (d.mLastLapTime != prevLastLap || Clock - pendingSince > 3))
            {
                float lt = d.mLastLapTime;
                if (lt > 0 && !pendingPit && !pendingInvalid) Push(LapTimes, lt, 6);
                int filled = 0;
                for (int k = 0; k < ncp; k++) if (pendingProfile[k] >= 0) filled++;
                if (lt > 0 && !pendingInvalid && filled > ncp * 0.9 && (BestProfileTime < 0 || lt < BestProfileTime))
                {
                    pendingProfile[0] = 0;
                    bestProfile = pendingProfile; BestProfileTime = lt;
                    SaveBest(d);
                }
                pendingProfile = null;
            }
            prevLastLap = d.mLastLapTime;

            // delta para a melhor volta
            HasDelta = false;
            if (bestProfile != null && ct >= 0)
            {
                float dist = d.mParticipantInfo[p].mCurrentLapDistance;
                double pos = dist / step;
                int a = (int)Math.Floor(pos);
                if (a >= 0 && a < ncp)
                {
                    int b = a + 1;
                    double ta = bestProfile[a];
                    double tb = b < ncp ? bestProfile[b] : BestProfileTime;
                    if (ta >= 0 && tb >= 0)
                    {
                        double refT = ta + (tb - ta) * (pos - a);
                        double dlt = ct - refT;
                        Delta = Math.Abs(dlt - Delta) > 1 ? dlt : Delta + (dlt - Delta) * 0.35;
                        HasDelta = true;
                    }
                }
            }
        }

        static void Push(List<float> l, float v, int max) { l.Add(v); while (l.Count > max) l.RemoveAt(0); }

        public float AvgFuel() { return Avg(FuelPerLap, 5); }

        /// <summary>De onde vem o consumo do widget (v3.6).</summary>
        public enum FuelSource { Nenhum, Medido, Parcial, Anterior }

        /// <summary>
        /// Litros por volta: a média das voltas medidas; sem ela, o gasto desde o começo da volta (ou da saída do box)
        /// dividido pela parte da volta já feita, a partir de 20%; sem isso, o consumo lembrado desta pista e carro.
        /// </summary>
        public float FuelEstimate(out FuelSource src)
        {
            float a = AvgFuel();
            if (a > 0) { src = FuelSource.Medido; return a; }
            if (partFuel >= 0 && TrackLen > 0)
            {
                float cov = (nowDist - partDist) / TrackLen, used = partFuel - nowFuel;
                if (cov >= 0.2f && cov <= 1.05f && used > 0.02f) { src = FuelSource.Parcial; return used / cov; }
            }
            if (RememberedFuel > 0) { src = FuelSource.Anterior; return RememberedFuel; }
            src = FuelSource.Nenhum; return -1;
        }

        // consumo lembrado (v3.6): melhores-voltas\consumo.txt, uma linha "pista_carro=litros" (média das últimas voltas)
        string FuelFile() { return DeltaDir == null ? null : Path.Combine(DeltaDir, "consumo.txt"); }
        string FuelKey(SharedMemory d) { return Path.GetFileNameWithoutExtension(BestFile(d)); }

        float LoadFuel(SharedMemory d)
        {
            try
            {
                string f = FuelFile();
                if (f == null || !File.Exists(f)) return -1;
                string key = FuelKey(d) + "=";
                foreach (string l in File.ReadAllLines(f))
                    if (l.StartsWith(key, StringComparison.Ordinal))
                    {
                        float v;
                        if (float.TryParse(l.Substring(key.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0) return v;
                    }
            }
            catch (Exception) { }
            return -1;
        }

        void SaveFuel(SharedMemory d)
        {
            try
            {
                string f = FuelFile();
                if (f == null) return;
                float v = AvgFuel();
                if (v <= 0) return;
                Directory.CreateDirectory(DeltaDir);
                string key = FuelKey(d) + "=";
                List<string> lines = new List<string>();
                if (File.Exists(f)) foreach (string l in File.ReadAllLines(f)) if (!l.StartsWith(key, StringComparison.Ordinal) && l.Trim().Length > 0) lines.Add(l);
                lines.Add(key + v.ToString("0.###", CultureInfo.InvariantCulture));
                File.WriteAllLines(f, lines.ToArray());
                RememberedFuel = v;
            }
            catch (Exception) { }
        }
        public float AvgLap(SharedMemory d)
        {
            float a = Avg(LapTimes, 5);
            if (a > 0) return a;
            if (d.mLastLapTime > 0) return d.mLastLapTime;
            if (d.mBestLapTime > 0) return d.mBestLapTime;
            return -1;
        }
        static float Avg(List<float> l, int last)
        {
            if (l.Count == 0) return -1;
            float s = 0; int c = 0;
            for (int i = Math.Max(0, l.Count - last); i < l.Count; i++) { s += l[i]; c++; }
            return s / c;
        }

        bool HasPass(int i, int x) { return passTime != null && passTime[i][x] >= 0; }

        /// <summary>Gap em segundos de j em relação a p na pista (positivo = j à frente). est=true quando estimado pela distância.</summary>
        public double RelGap(SharedMemory d, int p, int j, out bool est)
        {
            est = false;
            float dp = d.mParticipantInfo[p].mCurrentLapDistance, dj = d.mParticipantInfo[j].mCurrentLapDistance;
            float rel = Wrap(dj - dp);
            if (passTime != null)
            {
                if (rel >= 0)
                {
                    int x = Cp(dp);
                    if (HasPass(p, x) && HasPass(j, x))
                    {
                        double g = passTime[p][x] - passTime[j][x];
                        if (g >= 0 && g < 300) return g;
                    }
                }
                else
                {
                    int x = Cp(dj);
                    if (HasPass(p, x) && HasPass(j, x))
                    {
                        double g = passTime[j][x] - passTime[p][x];
                        if (g >= 0 && g < 300) return -g;
                    }
                }
            }
            est = true;
            float v = Math.Max(15f, d.mSpeeds[p] > 1 ? d.mSpeeds[p] : d.mSpeed);
            return rel / v;
        }

        /// <summary>Gap de c para o carro de referência r (r à frente na corrida). Retorna voltas inteiras em lapsBehind quando >= 1 volta.</summary>
        public double RaceGap(SharedMemory d, int c, int r, out int lapsBehind)
        {
            lapsBehind = 0;
            ParticipantInfo pc = d.mParticipantInfo[c], pr = d.mParticipantInfo[r];
            double tc = pc.mLapsCompleted + pc.mCurrentLapDistance / TrackLen;
            double tr = pr.mLapsCompleted + pr.mCurrentLapDistance / TrackLen;
            if (tr - tc >= 1) { lapsBehind = (int)Math.Floor(tr - tc); return -1; }
            if (passTime == null) return -1;
            int x = (int)(((lastCp[c] % ncp) + ncp) % ncp);
            if (HasPass(c, x) && HasPass(r, x))
            {
                double g = passTime[c][x] - passTime[r][x];
                if (g >= 0 && g < 600) return g;
            }
            float v = Math.Max(15f, d.mSpeeds[c]);
            return Math.Max(0, (tr - tc) * TrackLen / v);
        }

        int Cp(float dist)
        {
            int x = (int)Math.Floor(dist / step);
            return ((x % ncp) + ncp) % ncp;
        }

        float Wrap(float rel)
        {
            if (rel > TrackLen / 2) rel -= TrackLen;
            else if (rel < -TrackLen / 2) rel += TrackLen;
            return rel;
        }

        // ---- melhor volta salva em disco (por pista + carro) ----
        string BestFile(SharedMemory d)
        {
            string raw = d.Track() + "_" + SM.Str(d.mCarName);
            StringBuilder sb = new StringBuilder();
            foreach (char ch in raw) sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return Path.Combine(DeltaDir, sb.ToString() + ".csv");
        }

        void SaveBest(SharedMemory d)
        {
            if (DeltaDir == null) return;
            try
            {
                Directory.CreateDirectory(DeltaDir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(BestProfileTime.ToString("R", CultureInfo.InvariantCulture) + ";" + ncp);
                for (int k = 0; k < ncp; k++) sb.AppendLine(bestProfile[k].ToString("0.###", CultureInfo.InvariantCulture));
                File.WriteAllText(BestFile(d), sb.ToString());
            }
            catch (Exception) { }
        }

        void LoadBest(SharedMemory d)
        {
            if (DeltaDir == null) return;
            try
            {
                string f = BestFile(d);
                if (!File.Exists(f)) return;
                string[] lines = File.ReadAllLines(f);
                string[] head = lines[0].Split(';');
                int count = int.Parse(head[1], CultureInfo.InvariantCulture);
                if (count != ncp || lines.Length < ncp + 1) return;
                float[] prof = new float[ncp];
                for (int k = 0; k < ncp; k++) prof[k] = float.Parse(lines[k + 1], CultureInfo.InvariantCulture);
                bestProfile = prof;
                BestProfileTime = float.Parse(head[0], CultureInfo.InvariantCulture);
            }
            catch (Exception) { }
        }
    }
}
