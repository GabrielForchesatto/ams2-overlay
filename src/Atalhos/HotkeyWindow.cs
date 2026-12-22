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
    /// Recebe as teclas de atalho globais (RegisterHotKey) e os apertos lidos direto do teclado pelo KeyPoller.
    /// Pressed(id, veio da leitura direta?, hora do aperto em ms do relógio do Windows).
    /// </summary>
    sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern int GetMessageTime();
        public const int WM_HOTKEY = 0x312, WM_POLLED = 0x8000 + 0x31; // WM_APP + 0x31: aperto lido direto do teclado
        public event Action<int, bool, int> Pressed;
        readonly List<int> ids = new List<int>();
        public HotkeyWindow() { CreateHandle(new CreateParams()); }

        public bool Register(int id, uint mods, Keys key)
        {
            if (ids.Contains(id)) Unregister(id);
            bool ok = RegisterHotKey(Handle, id, mods | Hotkeys.MOD_NOREPEAT, (uint)key);
            if (ok) ids.Add(id);
            return ok;
        }

        public void Unregister(int id)
        {
            if (!ids.Contains(id)) return;
            UnregisterHotKey(Handle, id);
            ids.Remove(id);
        }

        public void UnregisterAll()
        {
            foreach (int id in ids) UnregisterHotKey(Handle, id);
            ids.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (Pressed != null)
            {
                if (m.Msg == WM_HOTKEY) Pressed(m.WParam.ToInt32(), false, GetMessageTime());
                else if (m.Msg == WM_POLLED) Pressed(m.WParam.ToInt32(), true, unchecked((int)m.LParam.ToInt64()));
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterAll();
            DestroyHandle();
        }
    }
}
