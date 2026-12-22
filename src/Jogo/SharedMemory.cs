using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AMS2Overlay
{
    // Espelho em C# do SharedMemory.h (versão 14) que acompanha o Automobilista 2
    // em "Automobilista 2\Support\SharedMemory". Mesma ordem de campos e alinhamento natural.
    public static class SM
    {
        public const int MAX = 64;
        public const int STR = 64;
        public const int COMPOUND = 40;
        public const string MAP_NAME = "$pcars2$";

        // GameState
        public const uint GAME_EXITED = 0, GAME_FRONT_END = 1, GAME_INGAME_PLAYING = 2, GAME_INGAME_PAUSED = 3,
            GAME_INGAME_INMENU_TIME_TICKING = 4, GAME_INGAME_RESTARTING = 5, GAME_INGAME_REPLAY = 6, GAME_FRONT_END_REPLAY = 7;

        // SessionState
        public const uint SESSION_INVALID = 0, SESSION_PRACTICE = 1, SESSION_TEST = 2, SESSION_QUALIFY = 3,
            SESSION_FORMATION_LAP = 4, SESSION_RACE = 5, SESSION_TIME_ATTACK = 6;

        // RaceState
        public const uint RACESTATE_INVALID = 0, RACESTATE_NOT_STARTED = 1, RACESTATE_RACING = 2, RACESTATE_FINISHED = 3,
            RACESTATE_DISQUALIFIED = 4, RACESTATE_RETIRED = 5, RACESTATE_DNF = 6;

        // Flag colours
        public const uint FLAG_NONE = 0, FLAG_GREEN = 1, FLAG_BLUE = 2, FLAG_WHITE_SLOW_CAR = 3, FLAG_WHITE_FINAL_LAP = 4,
            FLAG_RED = 5, FLAG_YELLOW = 6, FLAG_DOUBLE_YELLOW = 7, FLAG_BLACK_AND_WHITE = 8, FLAG_BLACK_ORANGE_CIRCLE = 9,
            FLAG_BLACK = 10, FLAG_CHEQUERED = 11;

        // Pit mode
        public const uint PIT_NONE = 0, PIT_DRIVING_INTO = 1, PIT_IN_PIT = 2, PIT_DRIVING_OUT = 3, PIT_IN_GARAGE = 4, PIT_DRIVING_OUT_GARAGE = 5;

        // Pit schedule
        public const uint PITSCHED_DRIVE_THROUGH = 5, PITSCHED_STOP_GO = 6;

        // Car flags
        public const uint CAR_HEADLIGHT = 1, CAR_ENGINE_ACTIVE = 2, CAR_ENGINE_WARNING = 4, CAR_SPEED_LIMITER = 8,
            CAR_ABS = 16, CAR_HANDBRAKE = 32, CAR_TCS = 64, CAR_SCS = 128;

        // DRS
        public const uint DRS_INSTALLED = 1, DRS_AVAILABLE_NOW = 8, DRS_ACTIVE = 16;

        public static string Str(byte[] b, int offset, int len)
        {
            if (b == null) return "";
            int n = 0;
            while (n < len && offset + n < b.Length && b[offset + n] != 0) n++;
            return Encoding.UTF8.GetString(b, offset, n).Trim();
        }

        public static string Str(byte[] b) { return b == null ? "" : Str(b, 0, b.Length); }

        public static void SetStr(byte[] b, int offset, int len, string s)
        {
            Array.Clear(b, offset, len);
            byte[] src = Encoding.UTF8.GetBytes(s ?? "");
            Array.Copy(src, 0, b, offset, Math.Min(src.Length, len - 1));
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct ParticipantInfo
    {
        [MarshalAs(UnmanagedType.U1)] public bool mIsActive;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mName;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mWorldPosition;
        public float mCurrentLapDistance;
        public uint mRacePosition;
        public uint mLapsCompleted;
        public uint mCurrentLap;
        public int mCurrentSector;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public class SharedMemory
    {
        public uint mVersion;
        public uint mBuildVersionNumber;

        public uint mGameState;
        public uint mSessionState;
        public uint mRaceState;

        public int mViewedParticipantIndex;
        public int mNumParticipants;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public ParticipantInfo[] mParticipantInfo;

        public float mUnfilteredThrottle;
        public float mUnfilteredBrake;
        public float mUnfilteredSteering;
        public float mUnfilteredClutch;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mCarName;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mCarClassName;

        public uint mLapsInEvent;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mTrackLocation;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mTrackVariation;
        public float mTrackLength;

        public int mNumSectors;
        [MarshalAs(UnmanagedType.U1)] public bool mLapInvalidated;
        public float mBestLapTime;
        public float mLastLapTime;
        public float mCurrentTime;
        public float mSplitTimeAhead;
        public float mSplitTimeBehind;
        public float mSplitTime;
        public float mEventTimeRemaining;
        public float mPersonalFastestLapTime;
        public float mWorldFastestLapTime;
        public float mCurrentSector1Time;
        public float mCurrentSector2Time;
        public float mCurrentSector3Time;
        public float mFastestSector1Time;
        public float mFastestSector2Time;
        public float mFastestSector3Time;
        public float mPersonalFastestSector1Time;
        public float mPersonalFastestSector2Time;
        public float mPersonalFastestSector3Time;
        public float mWorldFastestSector1Time;
        public float mWorldFastestSector2Time;
        public float mWorldFastestSector3Time;

        public uint mHighestFlagColour;
        public uint mHighestFlagReason;

        public uint mPitMode;
        public uint mPitSchedule;

        public uint mCarFlags;
        public float mOilTempCelsius;
        public float mOilPressureKPa;
        public float mWaterTempCelsius;
        public float mWaterPressureKPa;
        public float mFuelPressureKPa;
        public float mFuelLevel;
        public float mFuelCapacity;
        public float mSpeed;
        public float mRpm;
        public float mMaxRPM;
        public float mBrake;
        public float mThrottle;
        public float mClutch;
        public float mSteering;
        public int mGear;
        public int mNumGears;
        public float mOdometerKM;
        [MarshalAs(UnmanagedType.U1)] public bool mAntiLockActive;
        public int mLastOpponentCollisionIndex;
        public float mLastOpponentCollisionMagnitude;
        [MarshalAs(UnmanagedType.U1)] public bool mBoostActive;
        public float mBoostAmount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mOrientation;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mLocalVelocity;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mWorldVelocity;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mAngularVelocity;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mLocalAcceleration;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mWorldAcceleration;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public float[] mExtentsCentre;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public uint[] mTyreFlags;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public uint[] mTerrain;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreY;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreRPS;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreSlipSpeed;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreTemp;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreGrip;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreHeightAboveGround;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreLateralStiffness;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreWear;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mBrakeDamage;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mSuspensionDamage;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mBrakeTempCelsius;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreTreadTemp;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreLayerTemp;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreCarcassTemp;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreRimTemp;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreInternalAirTemp;

        public uint mCrashState;
        public float mAeroDamage;
        public float mEngineDamage;

        public float mAmbientTemperature;
        public float mTrackTemperature;
        public float mRainDensity;
        public float mWindSpeed;
        public float mWindDirectionX;
        public float mWindDirectionY;
        public float mCloudBrightness;

        // PCars2 (v8+)
        public uint mSequenceNumber;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mWheelLocalPositionY;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mSuspensionTravel;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mSuspensionVelocity;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mAirPressure;
        public float mEngineSpeed;
        public float mEngineTorque;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)] public float[] mWings;
        public float mHandBrake;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mCurrentSector1Times;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mCurrentSector2Times;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mCurrentSector3Times;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mFastestSector1Times;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mFastestSector2Times;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mFastestSector3Times;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mFastestLapTimes;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mLastLapTimes;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mLapsInvalidated;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public uint[] mRaceStates;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public uint[] mPitModes;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 192)] public float[] mOrientations;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public float[] mSpeeds;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4096)] public byte[] mCarNames;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4096)] public byte[] mCarClassNames;

        public int mEnforcedPitStopLap;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mTranslatedTrackLocation;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public byte[] mTranslatedTrackVariation;
        public float mBrakeBias;
        public float mTurboBoostPressure;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 160)] public byte[] mTyreCompound;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public uint[] mPitSchedules;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public uint[] mHighestFlagColours;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public uint[] mHighestFlagReasons;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)] public uint[] mNationalities;
        public float mSnowDensity;

        // AMS2 (v10+)
        public float mSessionDuration;
        public int mSessionAdditionalLaps;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreTempLeft;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreTempCenter;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mTyreTempRight;
        public uint mDrsState;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public float[] mRideHeight;
        public uint mJoyPad0;
        public uint mDPad;
        public int mAntiLockSetting;
        public int mTractionControlSetting;
        public int mErsDeploymentMode;
        [MarshalAs(UnmanagedType.U1)] public bool mErsAutoModeEnabled;
        public float mClutchTemp;
        public float mClutchWear;
        [MarshalAs(UnmanagedType.U1)] public bool mClutchOverheated;
        [MarshalAs(UnmanagedType.U1)] public bool mClutchSlipping;
        public int mYellowFlagState;
        [MarshalAs(UnmanagedType.U1)] public bool mSessionIsPrivate;
        public int mLaunchStage;

        public static readonly int Size = Marshal.SizeOf(typeof(SharedMemory));

        /// <summary>Cria uma instância zerada com todos os arrays alocados.</summary>
        public static SharedMemory CreateEmpty()
        {
            IntPtr p = Marshal.AllocHGlobal(Size);
            try
            {
                byte[] zero = new byte[Size];
                Marshal.Copy(zero, 0, p, Size);
                SharedMemory s = new SharedMemory();
                Marshal.PtrToStructure(p, s);
                return s;
            }
            finally { Marshal.FreeHGlobal(p); }
        }

        // ---- atalhos de leitura ----
        public string Name(int i) { return SM.Str(mParticipantInfo[i].mName); }
        public string CarName(int i) { return SM.Str(mCarNames, i * SM.STR, SM.STR); }
        public string CarClass(int i) { return SM.Str(mCarClassNames, i * SM.STR, SM.STR); }
        public string Compound(int t) { return SM.Str(mTyreCompound, t * SM.COMPOUND, SM.COMPOUND); }
        public string Track()
        {
            string t, v;
            TrackParts(out t, out v);
            return v.Length > 0 ? t + " " + v : t;
        }
        /// <summary>Local e traçado como entram em Track() (traduzidos, ou os originais se vierem vazios).</summary>
        public void TrackParts(out string location, out string variation)
        {
            location = SM.Str(mTranslatedTrackLocation);
            if (location.Length == 0) location = SM.Str(mTrackLocation);
            variation = SM.Str(mTranslatedTrackVariation);
            if (variation.Length == 0) variation = SM.Str(mTrackVariation);
        }
        /// <summary>
        /// Nome da pista para mostrar, sem repetir o local quando o traçado já o inclui
        /// ("Tarumã" + "Tarumã Internacional" → "Tarumã Internacional"; "Interlagos" + "GP" → "Interlagos GP").
        /// Track() continua igual porque nomeia os arquivos de melhores voltas e mapas.
        /// </summary>
        public string TrackName()
        {
            string t = SM.Str(mTranslatedTrackLocation);
            if (t.Length == 0) t = SM.Str(mTrackLocation);
            string v = SM.Str(mTranslatedTrackVariation);
            if (v.Length == 0) v = SM.Str(mTrackVariation);
            if (v.Length == 0) return t;
            if (t.Length == 0) return v;
            if (System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(v, t,
                    System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0) return v;
            return t + " " + v;
        }

        public bool InGame
        {
            get
            {
                return mGameState == SM.GAME_INGAME_PLAYING || mGameState == SM.GAME_INGAME_PAUSED ||
                       mGameState == SM.GAME_INGAME_INMENU_TIME_TICKING || mGameState == SM.GAME_INGAME_REPLAY;
            }
        }
        public int Player
        {
            get
            {
                int p = mViewedParticipantIndex;
                return (p >= 0 && p < SM.MAX) ? p : -1;
            }
        }
    }
}
