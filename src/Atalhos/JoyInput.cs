using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace AMS2Overlay
{
    /// <summary>
    /// v4.0: botões e d-pad do volante (ou controle) como atalho. Só leitura, pelo winmm (joyGetPosEx): não toma o
    /// dispositivo do jogo e o botão continua chegando ao AMS2. Limite do winmm: 16 dispositivos, 32 botões e 1 d-pad.
    /// Texto no overlay.ini: "Joy1:B5" (dispositivo 1, botão 5) ou "Joy1:Cima" / "Baixo" / "Esq" / "Dir" (d-pad).
    /// </summary>
    static class JoyInput
    {
        [StructLayout(LayoutKind.Sequential)]
        struct JOYINFOEX
        {
            public int dwSize, dwFlags, dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos, dwButtons, dwButtonNumber, dwPOV, dwReserved1, dwReserved2;
        }
        [DllImport("winmm.dll")] static extern int joyGetPosEx(int id, ref JOYINFOEX info);
        const int JOY_RETURNBUTTONS = 0x80, JOY_RETURNPOV = 0x40;
        public const int MaxDevices = 16;
        /// <summary>v4.4: "Joy*:Dir" = qualquer dispositivo. Parse devolve dev = AnyDev; no KeyPoller o Bind.Joy é AnyBind.</summary>
        public const int AnyDev = -1, AnyBind = 99;
        /// <summary>Códigos do d-pad (os botões são 0..31).</summary>
        public const int PovUp = 100, PovRight = 101, PovDown = 102, PovLeft = 103;
        static readonly string[] PovNames = { "Cima", "Dir", "Baixo", "Esq" };

        /// <summary>Estado do dispositivo (0..15): botões em bits e d-pad em centésimos de grau (-1 = solto). Falso se não existe.</summary>
        public static bool Read(int dev, out uint buttons, out int pov)
        {
            buttons = 0; pov = -1;
            JOYINFOEX j = new JOYINFOEX();
            j.dwSize = Marshal.SizeOf(typeof(JOYINFOEX));
            j.dwFlags = JOY_RETURNBUTTONS | JOY_RETURNPOV;
            try { if (joyGetPosEx(dev, ref j) != 0) return false; }
            catch { return false; }
            buttons = (uint)j.dwButtons;
            int p = j.dwPOV & 0xFFFF;
            pov = p == 0xFFFF ? -1 : p;
            return true;
        }

        public static bool Down(uint buttons, int pov, int code)
        {
            if (code >= 0 && code < 32) return (buttons & (1u << code)) != 0;
            if (pov < 0) return false;
            // cada direção vale 45° para cada lado (a diagonal conta para as duas)
            int target = (code - PovUp) * 9000;
            int diff = Math.Abs(pov - target); if (diff > 18000) diff = 36000 - diff;
            return code >= PovUp && code <= PovLeft && diff <= 4500;
        }

        /// <summary>Lê "Joy1:B5" ou "Joy2:Cima". dev sai de 0 a 15.</summary>
        public static bool Parse(string s, out int dev, out int code)
        {
            dev = -1; code = -1;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (!s.StartsWith("Joy", StringComparison.OrdinalIgnoreCase)) return false;
            int c = s.IndexOf(':');
            int n;
            if (c == 4 && s[3] == '*') n = AnyDev + 1; // "Joy*": qualquer volante
            else if (c < 4 || !int.TryParse(s.Substring(3, c - 3), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || n > MaxDevices) return false;
            string r = s.Substring(c + 1).Trim();
            for (int k = 0; k < 4; k++) if (r.Equals(PovNames[k], StringComparison.OrdinalIgnoreCase)) { dev = n - 1; code = PovUp + k; return true; }
            int b;
            if (r.Length > 1 && (r[0] == 'B' || r[0] == 'b') && int.TryParse(r.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out b) && b >= 1 && b <= 32)
            { dev = n - 1; code = b - 1; return true; }
            return false;
        }

        public static string Format(int dev, int code)
        {
            return "Joy" + (dev == AnyDev ? "*" : (dev + 1).ToString(CultureInfo.InvariantCulture)) + ":" + (code >= PovUp ? PovNames[code - PovUp] : "B" + (code + 1).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Texto para mostrar: "Volante 1 · botão 5", "Volante 1 · d-pad cima".</summary>
        public static string Display(string stored)
        {
            int dev, code;
            if (!Parse(stored, out dev, out code)) return stored;
            string[] pov = { "d-pad cima", "d-pad direita", "d-pad baixo", "d-pad esquerda" };
            return (dev == AnyDev ? "Volante" : "Volante " + (dev + 1)) + " · " + (code >= PovUp ? pov[code - PovUp] : "botão " + (code + 1));
        }

        /// <summary>
        /// Para gravar um atalho: guarda o que já estava apertado (base) e devolve o primeiro botão ou direção apertado
        /// depois disso, ou nulo. Chame com base = null na primeira vez.
        /// </summary>
        public static string FirstPressed(ref uint[] baseButtons, ref int[] basePov)
        {
            bool first = baseButtons == null;
            if (first) { baseButtons = new uint[MaxDevices]; basePov = new int[MaxDevices]; }
            for (int dev = 0; dev < MaxDevices; dev++)
            {
                uint b; int pov;
                if (!Read(dev, out b, out pov)) { baseButtons[dev] = 0; basePov[dev] = -1; continue; }
                if (first) { baseButtons[dev] = b; basePov[dev] = pov; continue; }
                uint fresh = b & ~baseButtons[dev];
                baseButtons[dev] &= b; // o que foi solto pode ser apertado de novo
                if (fresh != 0) for (int k = 0; k < 32; k++) if ((fresh & (1u << k)) != 0) return Format(dev, k);
                if (pov >= 0 && basePov[dev] < 0)
                    for (int code = PovUp; code <= PovLeft; code++) if (Down(0, pov, code) && pov % 9000 == 0) return Format(dev, code);
                if (pov < 0) basePov[dev] = -1;
            }
            return null;
        }
    }
}
