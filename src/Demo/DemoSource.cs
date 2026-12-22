using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>Gera uma corrida falsa para testar e posicionar os widgets sem o jogo aberto.</summary>
    public sealed class DemoSource
    {
        public readonly SharedMemory D = SharedMemory.CreateEmpty();
        const int N = 16;
        readonly float LEN;          // comprimento da pista (m)
        readonly DemoTrack track;    // pista real (traçado aprendido) ou nulo = traçado inventado
        const int PLAYER = 5;
        readonly Random rnd = new Random(7);
        double t;
        readonly double[] pos = new double[N], pace = new double[N], lapStart = new double[N];
        readonly double[] lastLap = new double[N], bestLap = new double[N];
        readonly double[] s1 = new double[N], s2 = new double[N], s3Last = new double[N]; // s3Last: S3 da última volta (v5.2)
        readonly double[] bestS1 = new double[N], bestS2 = new double[N], bestS3 = new double[N];
        readonly int[] pitLap = new int[N];
        double fuel = 62, wearBase = 0.03, steerSmooth, thrSmooth, brkSmooth;
        bool playerLapInvalid;
        double wetness;
        static readonly double[] DemoRain = { 0, 0.35, 0.7, 0.03 };
        /// <summary>
        /// Demonstração da transmissão: a "câmera" troca de carro a cada 10 s (8 primeiros), como um diretor de TV; o
        /// pelotão anda mais junto, um carro por vez vem subindo e há mais paradas nos boxes, para a torre, a batalha e os
        /// eventos terem o que mostrar. Desligado: câmera no carro do jogador da demo (widgets de pilotagem).
        /// </summary>
        public bool TvDemo;
        int charger = -1;     // carro que vem subindo no pelotão (troca a cada 2 min)
        double chargerUntil;
        int focusSlot = -1, focusCar = PLAYER; // carro da câmera de TV na janela de 10 s atual

        /// <summary>Liga o jeito transmissão e adianta a corrida até depois da 1ª volta (as ultrapassagens só contam a partir dela).</summary>
        public void StartTv()
        {
            TvDemo = true;
            for (int i = 0; i < N; i++) pace[i] = Pace(i, 0);
            pitLap[3] = 3; pitLap[8] = 4; pitLap[13] = 3;
            while (t < 95) Step(1 / 30.0);
        }

        /// <summary>Ritmo do carro i (m/s). Na transmissão o pelotão anda mais junto: mais disputa e troca de posição.</summary>
        double Pace(int i, double jitter)
        {
            double spread = TvDemo ? 0.0007 : 0.0022;
            return 51.0 * (1 - i * spread) * (1 + jitter) * (i >= N - 2 ? 0.95 : 1) * (i == PLAYER ? 1.002 : 1);
        }

        static readonly string[] Names = {
            "R. Albuquerque", "T. Moraes", "L. Fontana", "C. Brandt", "F. Queiroz", "Voce (demo)",
            "M. Okafor", "P. Lindqvist", "A. Ribeiro", "J. Castellano", "D. Novak", "S. Tavares",
            "H. Watanabe", "E. Duarte", "N. Petrov", "G. Salles" };

        public DemoSource() : this(null) { }

        /// <param name="track">Pista real da etapa (traçado aprendido); nulo = traçado inventado.</param>
        public DemoSource(DemoTrack track)
        {
            this.track = track;
            LEN = track != null ? track.Length : 4309f;
            for (int i = 0; i < N; i++)
            {
                // Grid escalonado. Os dois últimos começam uma volta atrás (para mostrar retardatários).
                double grid = LEN - 15 - i * 12;
                pos[i] = (i >= N - 2) ? grid - LEN * 0.55 : grid;
                pace[i] = Pace(i, 0);
                lapStart[i] = -1; lastLap[i] = -1; bestLap[i] = -1;
                bestS1[i] = bestS2[i] = bestS3[i] = -1;
                pitLap[i] = (i == 11) ? 2 : -1;
            }
            SharedMemory d = D;
            d.mVersion = 14;
            d.mGameState = SM.GAME_INGAME_PLAYING;
            d.mSessionState = SM.SESSION_RACE;
            d.mRaceState = SM.RACESTATE_RACING;
            d.mViewedParticipantIndex = PLAYER;
            d.mNumParticipants = N;
            SM.SetStr(d.mCarName, 0, 64, "Demo GT3");
            SM.SetStr(d.mCarClassName, 0, 64, "GT3");
            if (track != null)
            {
                // mesmo nome que o jogo publica: assim o mapa salvo da pista é encontrado
                SM.SetStr(d.mTrackLocation, 0, 64, track.Location); SM.SetStr(d.mTranslatedTrackLocation, 0, 64, track.Location);
                SM.SetStr(d.mTrackVariation, 0, 64, track.Variation); SM.SetStr(d.mTranslatedTrackVariation, 0, 64, track.Variation);
            }
            else SM.SetStr(d.mTrackLocation, 0, 64, "Pista de demonstração"); // traçado inventado: não leva nome de pista real
            d.mTrackLength = LEN;
            d.mLapsInEvent = 20;
            d.mSessionDuration = 0;
            d.mEventTimeRemaining = -1;
            d.mNumSectors = 3;
            d.mFuelCapacity = 100;
            d.mMaxRPM = 8800;
            d.mNumGears = 6;
            d.mBrakeBias = 0.56f;
            d.mAntiLockSetting = 3;
            d.mTractionControlSetting = 2;
            d.mAmbientTemperature = 24;
            d.mTrackTemperature = 33;
            d.mWaterTempCelsius = 88;
            d.mOilTempCelsius = 104;
            d.mAeroDamage = 0.04f;
            d.mBestLapTime = -1; d.mLastLapTime = -1;
            for (int k = 0; k < 4; k++) SM.SetStr(d.mTyreCompound, k * SM.COMPOUND, SM.COMPOUND, "Slick Medio");
            for (int i = 0; i < N; i++)
            {
                ParticipantInfo p = d.mParticipantInfo[i];
                p.mIsActive = true;
                SM.SetStr(p.mName, 0, 64, Names[i]);
                d.mParticipantInfo[i] = p;
                SM.SetStr(d.mCarNames, i * 64, 64, "Demo GT3");
                SM.SetStr(d.mCarClassNames, i * 64, 64, i >= N - 2 ? "GT4" : "GT3");
                d.mRaceStates[i] = SM.RACESTATE_RACING;
            }
        }

        /// <summary>Velocidade naquele ponto da volta, relativa ao ritmo base (51 m/s).</summary>
        double SpeedFactor(double x)
        {
            if (track != null) return track.Speed(x) / 51.0;
            double a = x / LEN * 2 * Math.PI;
            return 1 + 0.33 * Math.Sin(3 * a) + 0.12 * Math.Sin(7 * a + 1);
        }

        public SharedMemory Step(double dt)
        {
            SharedMemory d = D;
            t += dt;
            for (int i = 0; i < N; i++)
            {
                double x = ((pos[i] % LEN) + LEN) % LEN;
                double v = pace[i] * SpeedFactor(x);
                if (TvDemo && i == charger) v *= 1.008;
                int lapsDone = (int)Math.Floor(pos[i] / LEN);
                bool inPit = pitLap[i] >= 0 && lapsDone == pitLap[i] && x < 260;
                if (inPit) v = Math.Min(v, 22);
                double before = pos[i];
                pos[i] += v * dt;
                double xb = ((before % LEN) + LEN) % LEN, xa = ((pos[i] % LEN) + LEN) % LEN;
                // setores
                if (xb < LEN / 3 && xa >= LEN / 3 && lapStart[i] >= 0) s1[i] = t - lapStart[i];
                if (xb < 2 * LEN / 3 && xa >= 2 * LEN / 3 && lapStart[i] >= 0) s2[i] = t - lapStart[i] - s1[i];
                if (Math.Floor(pos[i] / LEN) > Math.Floor(before / LEN))
                {
                    if (lapStart[i] >= 0)
                    {
                        lastLap[i] = t - lapStart[i];
                        double s3 = lastLap[i] - s1[i] - s2[i];
                        bool valid = !(i == PLAYER && playerLapInvalid);
                        if (valid && (bestLap[i] < 0 || lastLap[i] < bestLap[i])) bestLap[i] = lastLap[i];
                        if (bestS1[i] < 0 || s1[i] < bestS1[i]) bestS1[i] = s1[i];
                        if (bestS2[i] < 0 || s2[i] < bestS2[i]) bestS2[i] = s2[i];
                        if (bestS3[i] < 0 || s3 < bestS3[i]) bestS3[i] = s3;
                        s3Last[i] = s3;
                    }
                    lapStart[i] = t;
                    s1[i] = s2[i] = -1;
                    pace[i] = Pace(i, (rnd.NextDouble() - 0.5) * (TvDemo ? 0.012 : 0.008));
                    if (i == PLAYER) playerLapInvalid = rnd.NextDouble() < 0.15;
                }
                ParticipantInfo p = d.mParticipantInfo[i];
                p.mCurrentLapDistance = (float)xa;
                if (p.mWorldPosition == null || p.mWorldPosition.Length < 3) p.mWorldPosition = new float[3];
                double wx, wz;
                TrackXZ(xa, out wx, out wz); // traçado da pista (real ou inventado), para o mapa da transmissão
                p.mWorldPosition[0] = (float)wx;
                p.mWorldPosition[2] = (float)wz;
                p.mLapsCompleted = (uint)Math.Max(0, Math.Floor(pos[i] / LEN));
                p.mCurrentLap = p.mLapsCompleted + 1;
                p.mCurrentSector = xa < LEN / 3 ? 0 : (xa < 2 * LEN / 3 ? 1 : 2);
                d.mParticipantInfo[i] = p;
                d.mSpeeds[i] = (float)v;
                d.mLastLapTimes[i] = (float)lastLap[i];
                d.mFastestLapTimes[i] = (float)bestLap[i];
                d.mPitModes[i] = inPit ? SM.PIT_IN_PIT : SM.PIT_NONE;
            }
            // posições
            int[] order = new int[N];
            for (int i = 0; i < N; i++) order[i] = i;
            Array.Sort(order, (a, b) => pos[b].CompareTo(pos[a]));
            for (int k = 0; k < N; k++)
            {
                ParticipantInfo p = d.mParticipantInfo[order[k]];
                p.mRacePosition = (uint)(k + 1);
                d.mParticipantInfo[order[k]] = p;
            }
            if (TvDemo)
            {
                int slot = (int)(t / 10);
                if (slot != focusSlot) { focusSlot = slot; focusCar = order[slot % 8]; } // fica no mesmo carro até a próxima troca
            }
            d.mViewedParticipantIndex = TvDemo ? focusCar : PLAYER;
            if (TvDemo && t >= chargerUntil) { charger = order[8]; chargerUntil = t + 120; } // quem está em P9 vem subindo

            // carro do jogador
            int pl = PLAYER;
            double px = d.mParticipantInfo[pl].mCurrentLapDistance;
            double f = SpeedFactor(px), f2 = SpeedFactor(px + 25);
            double trend = (f2 - f) * 12;
            double thr = Clamp(0.55 + trend * 2.5, 0, 1), brk = Clamp(-trend * 2.2 - 0.25, 0, 1);
            thrSmooth += (thr - thrSmooth) * Math.Min(1, dt * 12);
            brkSmooth += (brk - brkSmooth) * Math.Min(1, dt * 14);
            double steer = 0.45 * Math.Sin(px / LEN * 2 * Math.PI * 5 + 0.7) * (1.4 - f);
            steerSmooth += (steer - steerSmooth) * Math.Min(1, dt * 8);
            d.mThrottle = d.mUnfilteredThrottle = (float)thrSmooth;
            d.mBrake = d.mUnfilteredBrake = (float)brkSmooth;
            d.mSteering = d.mUnfilteredSteering = (float)steerSmooth;
            d.mClutch = d.mUnfilteredClutch = 0;
            d.mAntiLockActive = brkSmooth > 0.85;
            double ms = d.mSpeeds[pl];
            d.mSpeed = (float)ms;
            double kmh = ms * 3.6;
            int gear = (int)Clamp(1 + Math.Floor((kmh - 30) / 38), 1, 6);
            double lo = 30 + (gear - 1) * 38 - 10;
            d.mGear = gear;
            d.mRpm = (float)Clamp(4200 + (kmh - lo) / 48 * 4600, 3000, 8750);
            d.mCarFlags = SM.CAR_ENGINE_ACTIVE | SM.CAR_ABS | SM.CAR_TCS;

            double lapFrac = px / LEN;
            fuel -= (ms * dt) / LEN * 2.62;
            d.mFuelLevel = (float)(fuel / d.mFuelCapacity);
            for (int k = 0; k < 4; k++)
            {
                double baseT = 84 + (k < 2 ? 4 : 0) + 6 * Math.Sin(t * 0.25 + k);
                d.mTyreTempLeft[k] = (float)(baseT + (k % 2 == 0 ? 4 : -3));
                d.mTyreTempCenter[k] = (float)(baseT + 1);
                d.mTyreTempRight[k] = (float)(baseT + (k % 2 == 0 ? -3 : 4));
                d.mTyreTemp[k] = d.mTyreTempCenter[k];
                d.mAirPressure[k] = (float)(26.8 + (k < 2 ? 0.6 : 0) + 0.4 * Math.Sin(t * 0.2 + k));
                d.mTyreWear[k] = (float)(wearBase + t * 0.00011 * (k < 2 ? 1.2 : 1));
                d.mBrakeTempCelsius[k] = (float)(320 + 420 * brkSmooth + (k < 2 ? 60 : 0));
                d.mTyreFlags[k] = 7;
            }
            d.mWaterTempCelsius = (float)(88 + 3 * Math.Sin(t * 0.05));
            d.mOilTempCelsius = (float)(104 + 4 * Math.Sin(t * 0.04));
            d.mSuspensionDamage[1] = 0.12f;

            // tempos
            d.mCurrentTime = lapStart[pl] >= 0 ? (float)(t - lapStart[pl]) : -1;
            d.mLastLapTime = (float)lastLap[pl];
            d.mBestLapTime = (float)bestLap[pl];
            d.mPersonalFastestLapTime = (float)bestLap[pl];
            d.mLapInvalidated = playerLapInvalid && lapFrac > 0.4;
            d.mCurrentSector1Time = (float)s1[pl];
            d.mCurrentSector2Time = (float)s2[pl];
            d.mCurrentSector3Time = -1;
            d.mPersonalFastestSector1Time = (float)bestS1[pl];
            d.mPersonalFastestSector2Time = (float)bestS2[pl];
            d.mPersonalFastestSector3Time = (float)bestS3[pl];
            double w1 = -1, w2 = -1, w3 = -1, wl = -1;
            for (int i = 0; i < N; i++)
            {
                if (bestS1[i] > 0 && (w1 < 0 || bestS1[i] < w1)) w1 = bestS1[i];
                if (bestS2[i] > 0 && (w2 < 0 || bestS2[i] < w2)) w2 = bestS2[i];
                if (bestS3[i] > 0 && (w3 < 0 || bestS3[i] < w3)) w3 = bestS3[i];
                if (bestLap[i] > 0 && (wl < 0 || bestLap[i] < wl)) wl = bestLap[i];
            }
            // como o jogo: mFastestSectorX = melhor setor do jogador; mFastestSectorXTimes[i] = de cada carro (v4.3)
            d.mFastestSector1Time = (float)bestS1[pl]; d.mFastestSector2Time = (float)bestS2[pl]; d.mFastestSector3Time = (float)bestS3[pl];
            for (int i = 0; i < N; i++) { d.mFastestSector1Times[i] = (float)bestS1[i]; d.mFastestSector2Times[i] = (float)bestS2[i]; d.mFastestSector3Times[i] = (float)bestS3[i]; }
            // setores de cada carro (v5.2): os da volta atual e o S3 da anterior, como o jogo
            for (int i = 0; i < N; i++) { d.mCurrentSector1Times[i] = (float)s1[i]; d.mCurrentSector2Times[i] = (float)s2[i]; d.mCurrentSector3Times[i] = s3Last[i] > 0 ? (float)s3Last[i] : -1; }
            d.mWorldFastestLapTime = (float)wl;

            // clima: 4 fases ao longo das 20 voltas; a chuva segue as fases e a pista molha/seca com atraso
            double laps = WeatherNames.LeaderLaps(d);
            double ph = Clamp(Clamp(laps / d.mLapsInEvent, 0, 1) * 4 - 0.5, 0, 3); // cada fase vale no meio do seu trecho
            int pi = (int)Math.Min(2, Math.Floor(ph));
            double rainNow = DemoRain[pi] + (DemoRain[pi + 1] - DemoRain[pi]) * (ph - pi);
            d.mRainDensity = (float)rainNow;
            wetness += (rainNow - wetness) * Math.Min(1, dt / (rainNow > wetness ? 40 : 120));
            d.mTrackTemperature = (float)(33 - 9 * wetness - 3 * rainNow);
            d.mAmbientTemperature = (float)(24 - 4 * rainNow);
            // vento falso e direção do carro (para a seta do vento no widget de clima)
            d.mWindSpeed = (float)(3 + 2 * Math.Sin(t / 40)); // m/s, como o jogo
            d.mWindDirectionX = 0.6f; d.mWindDirectionY = 0.8f;
            double hx0, hz0, hx1, hz1, pd = d.mParticipantInfo[pl].mCurrentLapDistance;
            TrackXZ(pd, out hx0, out hz0); TrackXZ(pd + 5, out hx1, out hz1);
            if (d.mOrientation != null && d.mOrientation.Length > 1) d.mOrientation[1] = (float)Math.Atan2(hx1 - hx0, hz1 - hz0);

            // bandeira amarela de 6 s a cada 45 s; azul quando um retardatário... (só para exibir)
            double cyc = t % 45;
            bool yellow = cyc > 30 && cyc < 36;
            d.mHighestFlagColour = yellow ? SM.FLAG_YELLOW : SM.FLAG_NONE;
            // a transmissão lê a bandeira de cada carro: amarela para os que chegam no "incidente" (P4 a P7)
            if (d.mHighestFlagColours != null)
                for (int k = 0; k < N; k++) d.mHighestFlagColours[order[k]] = yellow && k >= 3 && k <= 6 ? SM.FLAG_YELLOW : SM.FLAG_NONE;
            // punições de exemplo (v2.4): P10 com drive-through e P8 com stop & go em ciclos de 5 min, P5 com advertência
            // de 30 s a cada 2 min, e voltas invalidadas espalhadas (uma em cada cinco, depois de 40% da volta)
            if (d.mPitSchedules == null) d.mPitSchedules = new uint[SM.MAX];
            if (d.mLapsInvalidated == null) d.mLapsInvalidated = new byte[SM.MAX];
            double c300 = t % 300;
            for (int k = 0; k < N; k++)
            {
                int i = order[k];
                d.mPitSchedules[i] = k == 9 && c300 < 150 ? SM.PITSCHED_DRIVE_THROUGH : (k == 7 && c300 >= 150 && c300 < 260 ? SM.PITSCHED_STOP_GO : 0u);
                if (k == 4 && t % 120 < 30 && !yellow && d.mHighestFlagColours != null) d.mHighestFlagColours[i] = SM.FLAG_BLACK_AND_WHITE;
                ParticipantInfo pk = d.mParticipantInfo[i];
                bool inv = i != pl && (pk.mCurrentLap * 7 + i) % 5 == 0 && pk.mCurrentLapDistance > LEN * 0.4;
                d.mLapsInvalidated[i] = (byte)(i == pl ? (d.mLapInvalidated ? 1 : 0) : (inv ? 1 : 0));
            }
            d.mPitSchedule = d.mPitSchedules[pl];
            d.mPitMode = d.mPitModes[pl];
            d.mSequenceNumber += 2;
            return d;
        }

        static double Clamp(double v, double a, double b) { return v < a ? a : (v > b ? b : v); }
        /// <summary>Posição no mundo a uma distância da linha de chegada: traçado aprendido da pista ou o inventado.</summary>
        void TrackXZ(double dist, out double x, out double z)
        {
            if (track != null) { track.At(dist, out x, out z); return; }
            double s = dist / LEN * 2 * Math.PI, rr = 1 + 0.22 * Math.Cos(2 * s) + 0.12 * Math.Sin(3 * s);
            x = 620 * rr * Math.Cos(s); z = 380 * rr * Math.Sin(s);
        }
    }
}
