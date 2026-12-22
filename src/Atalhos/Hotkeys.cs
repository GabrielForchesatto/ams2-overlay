using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AMS2Overlay
{
    /// <summary>
    /// Ações com tecla de atalho e o texto que vai no overlay.ini ([atalhos]).
    /// Formato guardado: "8", "NumPad9", "Ctrl+9", "Ctrl+Alt+L", "Shift+F5", "Nenhum".
    /// v4.4: todo atalho de teclado vale só com o AMS2 em primeiro plano (o Ctrl+W, Ctrl+T etc. continuam normais nos
    /// outros programas), menos "Abrir este painel" com Ctrl/Alt. geral.atalhos_em_tudo = 1 faz valer em tudo.
    /// Padrões (v4.4) = os do autor: Ctrl+Q/W/E/R/T e o d-pad de qualquer volante no painel de páginas.
    /// </summary>
    public static class Hotkeys
    {
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;

        public sealed class Action
        {
            public int Id; public string Key, Label, Default;
        }

        public static readonly Action[] All = {
            new Action { Id = 1, Key = "travar",    Label = "Travar / destravar (mover widgets)",   Default = "Ctrl+Q" },
            new Action { Id = 2, Key = "mostrar",   Label = "Mostrar / ocultar todos os widgets",   Default = "Ctrl+W" },
            // Id 3 (demonstração) saiu na v4.3: o usuário não vê mais a corrida falsa
            new Action { Id = 4, Key = "painel",    Label = "Abrir este painel",                    Default = None },
            new Action { Id = 5, Key = "resultado", Label = "Transmissão: mostrar/ocultar a classificação", Default = "Ctrl+E" },
            // v5.1: sigla de 3 letras ou nome inteiro na Classificação da TV e na do OBS (pedido de um usuário, 02/12)
            new Action { Id = 12, Key = "sigla_nome", Label = "Transmissão: trocar sigla / nome", Default = "Ctrl+S" },
            new Action { Id = 6, Key = "modo",      Label = "Modo piloto / transmissão (TV na tela)", Default = "Ctrl+R" },
            new Action { Id = 7, Key = "restaurar", Label = "Restaurar: mostrar todos os widgets",  Default = "Ctrl+T" },
            // v4.0: painel de páginas (aceitam botão ou d-pad do volante: "Joy1:B5", "Joy1:Cima"; v4.4: "Joy*" = qualquer volante)
            new Action { Id = 8,  Key = "pagina_seguinte", Label = "Painel de páginas: página seguinte", Default = "Joy*:Dir" },
            new Action { Id = 9,  Key = "pagina_anterior", Label = "Painel de páginas: página anterior", Default = "Joy*:Esq" },
            new Action { Id = 10, Key = "pagina_cima",     Label = "Painel de páginas: para cima",       Default = "Joy*:Cima" },
            new Action { Id = 11, Key = "pagina_baixo",    Label = "Painel de páginas: para baixo",      Default = "Joy*:Baixo" },
        };

        public const string None = "Nenhum";

        public static string Get(Config cfg, Action a) { return cfg.Get("atalhos", a.Key, a.Default); }

        /// <summary>v4.4: atalhos de teclado valem em qualquer programa? (antes era só para teclas sozinhas)</summary>
        public static bool Everywhere(Config cfg) { return cfg.GetB("geral", "atalhos_em_tudo", cfg.GetB("geral", "atalhos_simples_em_tudo", false)); }

        /// <summary>Com Ctrl, Alt ou Win o atalho não atrapalha a digitação: pode valer em qualquer programa.</summary>
        public static bool IsGlobal(uint mods) { return (mods & (MOD_CONTROL | MOD_ALT | MOD_WIN)) != 0; }

        public static uint ModsFrom(Keys modifiers)
        {
            return ((modifiers & Keys.Control) != 0 ? MOD_CONTROL : 0) | ((modifiers & Keys.Alt) != 0 ? MOD_ALT : 0) | ((modifiers & Keys.Shift) != 0 ? MOD_SHIFT : 0);
        }

        public static bool IsModifierKey(Keys k)
        {
            return k == Keys.ControlKey || k == Keys.LControlKey || k == Keys.RControlKey || k == Keys.ShiftKey || k == Keys.LShiftKey ||
                   k == Keys.RShiftKey || k == Keys.Menu || k == Keys.LMenu || k == Keys.RMenu || k == Keys.LWin || k == Keys.RWin;
        }

        /// <summary>Lê "Ctrl+9", "Ctrl + 9", "8", "Num 9", "NumPad9", "F5", "Oem1"... Falso se vazio, "Nenhum" ou inválido.</summary>
        public static bool Parse(string s, out uint mods, out Keys key)
        {
            mods = 0; key = Keys.None;
            if (string.IsNullOrEmpty(s) || s.Trim().Equals(None, StringComparison.OrdinalIgnoreCase)) return false;
            string[] parts = s.Split('+');
            // "Num +" vira ["Num ", ""]: junta de volta
            List<string> tokens = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (p.Length == 0 && tokens.Count > 0 && tokens[tokens.Count - 1].Equals("Num", StringComparison.OrdinalIgnoreCase)) { tokens[tokens.Count - 1] = "Num +"; continue; }
                if (p.Length == 0) continue;
                tokens.Add(p);
            }
            if (tokens.Count == 0) return false;
            for (int i = 0; i < tokens.Count - 1; i++)
            {
                switch (tokens[i].ToLowerInvariant())
                {
                    case "ctrl": case "control": mods |= MOD_CONTROL; break;
                    case "alt": mods |= MOD_ALT; break;
                    case "shift": mods |= MOD_SHIFT; break;
                    case "win": mods |= MOD_WIN; break;
                    default: return false;
                }
            }
            key = KeyFromToken(tokens[tokens.Count - 1]);
            return key != Keys.None && !IsModifierKey(key);
        }

        static Keys KeyFromToken(string t)
        {
            t = t.Trim();
            if (t.Length == 1 && char.IsDigit(t[0])) return Keys.D0 + (t[0] - '0');
            if (t.StartsWith("Num ", StringComparison.OrdinalIgnoreCase))
            {
                string r = t.Substring(4).Trim();
                if (r.Length == 1 && char.IsDigit(r[0])) return Keys.NumPad0 + (r[0] - '0');
                switch (r) { case "*": return Keys.Multiply; case "+": return Keys.Add; case "-": return Keys.Subtract; case "/": return Keys.Divide; case ",": case ".": return Keys.Decimal; }
                return Keys.None;
            }
            Keys k;
            if (Enum.TryParse(t, true, out k) && Enum.IsDefined(typeof(Keys), k)) return k;
            return Keys.None;
        }

        /// <summary>Texto guardado no overlay.ini.</summary>
        public static string Format(uint mods, Keys key)
        {
            string s = ((mods & MOD_CONTROL) != 0 ? "Ctrl+" : "") + ((mods & MOD_ALT) != 0 ? "Alt+" : "") + ((mods & MOD_SHIFT) != 0 ? "Shift+" : "") + ((mods & MOD_WIN) != 0 ? "Win+" : "");
            if (key == Keys.None || IsModifierKey(key)) return s.TrimEnd('+');
            if (key >= Keys.D0 && key <= Keys.D9) return s + (char)('0' + (key - Keys.D0));
            return s + key.ToString();
        }

        /// <summary>Texto para mostrar: "Ctrl + 9", "Num 9", "Ç", "Nenhum".</summary>
        public static string Display(string stored)
        {
            uint mods; Keys key;
            int jd, jc;
            if (JoyInput.Parse(stored, out jd, out jc)) return JoyInput.Display(stored);
            if (!Parse(stored, out mods, out key)) return string.IsNullOrEmpty(stored) || stored == None ? "Nenhum" : stored;
            return DisplayMods(mods) + KeyName(key);
        }

        public static string DisplayMods(uint mods)
        {
            return ((mods & MOD_CONTROL) != 0 ? "Ctrl + " : "") + ((mods & MOD_ALT) != 0 ? "Alt + " : "") + ((mods & MOD_SHIFT) != 0 ? "Shift + " : "") + ((mods & MOD_WIN) != 0 ? "Win + " : "");
        }

        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint mapType);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetKeyNameText(int lParam, StringBuilder name, int size);

        public static string KeyName(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + (k - Keys.D0))).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "Num " + (char)('0' + (k - Keys.NumPad0));
            if ((k >= Keys.F1 && k <= Keys.F24) || (k >= Keys.A && k <= Keys.Z)) return k.ToString();
            switch (k)
            {
                case Keys.Multiply: return "Num *";
                case Keys.Add: return "Num +";
                case Keys.Subtract: return "Num -";
                case Keys.Divide: return "Num /";
                case Keys.Decimal: return "Num ,";
                case Keys.Space: return "Espaco";
                case Keys.Return: return "Enter";
                case Keys.Back: return "Backspace";
                case Keys.Tab: return "Tab";
                case Keys.Escape: return "Esc";
                case Keys.Insert: return "Insert";
                case Keys.Delete: return "Delete";
                case Keys.Home: return "Home";
                case Keys.End: return "End";
                case Keys.PageUp: return "Page Up";
                case Keys.PageDown: return "Page Down";
                case Keys.Up: return "Seta acima";
                case Keys.Down: return "Seta abaixo";
                case Keys.Left: return "Seta esquerda";
                case Keys.Right: return "Seta direita";
                case Keys.Pause: return "Pause";
                case Keys.Scroll: return "Scroll Lock";
                case Keys.CapsLock: return "Caps Lock";
                case Keys.NumLock: return "Num Lock";
                case Keys.PrintScreen: return "Print Screen";
            }
            try
            {
                // teclas de pontuação: nome do layout do teclado (ex.: Ç, ´, ~ no ABNT2)
                uint sc = MapVirtualKey((uint)k, 0);
                if (sc != 0)
                {
                    StringBuilder sb = new StringBuilder(32);
                    if (GetKeyNameText((int)(sc << 16), sb, sb.Capacity) > 0) return sb.ToString().ToUpperInvariant();
                }
            }
            catch { }
            return k.ToString();
        }
    }
}
