using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading;

namespace AMS2Overlay
{
    /// <summary>Nomes dos climas do AMS2 em português e cor de cada tipo.</summary>
    public static class WeatherNames
    {
        static readonly string[][] Map = {
            new[] { "heavyfogwithrain", "Neblina e chuva", "rain" },
            new[] { "fogwithrain", "Neblina e chuva", "rain" },
            new[] { "heavyfog", "Neblina forte", "fog" },
            new[] { "thunderstorm", "Temporal", "storm" },
            new[] { "storm", "Tempestade", "storm" },
            new[] { "heavyrain", "Chuva forte", "storm" },
            new[] { "lightrain", "Chuva fraca", "rain" },
            new[] { "rain", "Chuva", "rain" },
            new[] { "blizzard", "Nevasca", "snow" },
            new[] { "snow", "Neve", "snow" },
            new[] { "lightcloud", "Poucas nuvens", "cloud1" },
            new[] { "mediumcloud", "Nublado", "cloud2" },
            new[] { "heavycloud", "Muito nublado", "cloud3" },
            new[] { "overcast", "Encoberto", "cloud3" },
            new[] { "cloud", "Nublado", "cloud2" },
            new[] { "clear", "Ceu limpo", "clear" },
            new[] { "sunny", "Ensolarado", "clear" },
            new[] { "hazy", "Nevoa seca", "fog" },
            new[] { "haze", "Nevoa seca", "fog" },
            new[] { "fog", "Neblina", "fog" },
            new[] { "random", "Aleatorio", "random" },
        };

        public static string Pt(string raw, out Color c)
        {
            c = Theme.Dim;
            if (string.IsNullOrEmpty(raw)) return "?";
            if (raw.StartsWith("#")) return "Clima " + raw;
            string k = raw.ToLowerInvariant().Replace("weather_", "").Replace("_", "").Replace(" ", "");
            k = k.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            foreach (string[] e in Map)
                if (k.Contains(e[0])) { c = KindColor(e[2]); return e[1]; }
            string s = raw.StartsWith("Weather_", StringComparison.OrdinalIgnoreCase) ? raw.Substring(8) : raw;
            return s.Replace('_', ' ');
        }

        static Color KindColor(string kind)
        {
            switch (kind)
            {
                case "clear": return Color.FromArgb(250, 200, 60);
                case "cloud1": return Color.FromArgb(205, 215, 228);
                case "cloud2": return Color.FromArgb(160, 170, 186);
                case "cloud3": return Color.FromArgb(118, 126, 140);
                case "rain": return Color.FromArgb(70, 150, 255);
                case "storm": return Color.FromArgb(160, 100, 255);
                case "fog": return Color.FromArgb(190, 188, 170);
                case "snow": return Color.FromArgb(235, 240, 250);
                case "random": return Theme.Orange;
                default: return Theme.Dim;
            }
        }

        /// <summary>Classe de chuva medida pelo jogo (mRainDensity 0..1).</summary>
        public static int RainClass(float r) { return r < 0.02f ? 0 : (r < 0.20f ? 1 : (r < 0.55f ? 2 : 3)); }
        public static readonly string[] RainText = { "Seco", "Garoa", "Chuva", "Chuva forte" };
        public static readonly Color[] RainColor = { Color.FromArgb(250, 200, 60), Color.FromArgb(140, 190, 255), Color.FromArgb(70, 150, 255), Color.FromArgb(160, 100, 255) };

        /// <summary>Pista: 0 seca, 1 úmida, 2 molhada, 3 encharcada (WetnessAverage do servidor, 0..1).</summary>
        public static int WetClass(float w) { return w < 0.05f ? 0 : (w < 0.30f ? 1 : (w < 0.65f ? 2 : 3)); }
        public static readonly string[] WetText = { "seca", "umida", "molhada", "encharcada" };

        /// <summary>Progresso do líder em voltas (para posicionar o "agora" nas fases).</summary>
        public static double LeaderLaps(SharedMemory d)
        {
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            float len = Math.Max(100f, d.mTrackLength);
            double best = -1;
            for (int i = 0; i < n; i++)
            {
                ParticipantInfo p = d.mParticipantInfo[i];
                if (!p.mIsActive || p.mRacePosition != 1) continue;
                double dist = p.mCurrentLapDistance;
                if (p.mLapsCompleted == 0 && dist > len * 0.8) dist = 0; // ainda no grid, antes da linha
                best = p.mLapsCompleted + Math.Max(0, Math.Min(1, dist / len));
            }
            return best;
        }
    }
}
