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
    /// Lê o teclado direto (GetAsyncKeyState, o mesmo método do OBS) enquanto o AMS2 está em primeiro plano.
    /// Motivo: o AMS2 lê o teclado pelo DirectInput e, com ele na frente, o Windows não entrega a nenhum programa os
    /// atalhos registrados (RegisterHotKey). No fórum da Reiza há o mesmo sintoma com Print Screen, Win+Shift+S e ShareX.
    /// A leitura não bloqueia a tecla (o jogo também a recebe). Cada aperto vira um aviso só (borda de subida), com os
    /// modificadores exatos: Ctrl + 1 não dispara com Ctrl + Shift + 1, igual ao registro do Windows.
    /// </summary>
    sealed class KeyPoller : IDisposable
    {
        /// <summary>Joy = 0: tecla (Mods + Key). Joy = 1..16: botão ou d-pad (Code) desse dispositivo (v4.0). Joy = JoyInput.AnyBind: qualquer dispositivo (v4.4).</summary>
        public struct Bind { public int Id; public uint Mods; public Keys Key; public int Joy, Code; }
        /// <summary>Estado de um dispositivo (0..15); os testes trocam por um volante simulado.</summary>
        internal delegate bool JoyReader(int dev, out uint buttons, out int pov);
        internal JoyReader ReadJoy = JoyInput.Read;
        readonly uint[] joyB = new uint[JoyInput.MaxDevices];
        readonly int[] joyP = new int[JoyInput.MaxDevices];
        readonly bool[] joyOk = new bool[JoyInput.MaxDevices], joyRead = new bool[JoyInput.MaxDevices];
        // dispositivo que não respondeu (volante desligado): tenta de novo só a cada 2 s, porque a consulta que falha é lenta
        readonly int[] joyRetry = new int[JoyInput.MaxDevices];
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        /// <summary>Estado de uma tecla (os testes trocam por um teclado simulado).</summary>
        internal Func<int, bool> IsDown = vk => (GetAsyncKeyState(vk) & 0x8000) != 0;
        /// <summary>O que fazer com um aperto (id). Padrão: avisa a janela de atalhos, com a hora do aperto.</summary>
        internal Action<int> Fire;

        readonly ManualResetEvent wake = new ManualResetEvent(false);
        volatile bool active, stop;
        volatile Bind[] binds = new Bind[0];
        Bind[] cur;
        bool[] was = new bool[0];
        bool primed; // primeira leitura depois de ligar: só anota o que já estava apertado, sem disparar

        /// <param name="target">Janela que recebe WM_POLLED.</param>
        /// <param name="runThread">Falso nos testes: a leitura é feita chamando Step().</param>
        public KeyPoller(IntPtr target, bool runThread)
        {
            Fire = id => PostMessage(target, HotkeyWindow.WM_POLLED, new IntPtr(id), new IntPtr(Environment.TickCount));
            if (!runThread) return;
            Thread t = new Thread(Loop) { IsBackground = true, Name = "leitura-teclado", Priority = ThreadPriority.Highest };
            t.Start();
        }

        public void SetBinds(Bind[] b) { binds = b ?? new Bind[0]; }

        /// <summary>Ligado só com o AMS2 na frente; desligado, a thread fica parada, sem custo.</summary>
        public bool Active
        {
            get { return active; }
            set
            {
                if (value == active) return;
                active = value;
                if (value) wake.Set(); else wake.Reset();
            }
        }

        uint ModsNow()
        {
            return (IsDown(0x11) ? Hotkeys.MOD_CONTROL : 0) | (IsDown(0x12) ? Hotkeys.MOD_ALT : 0) |
                   (IsDown(0x10) ? Hotkeys.MOD_SHIFT : 0) | (IsDown(0x5B) || IsDown(0x5C) ? Hotkeys.MOD_WIN : 0);
        }

        /// <summary>Uma leitura: dispara cada atalho que acabou de ser apertado.</summary>
        internal void Step()
        {
            if (!active) { primed = false; return; }
            Bind[] b = binds;
            if (!ReferenceEquals(b, cur)) { cur = b; was = new bool[b.Length]; primed = false; }
            uint mods = ModsNow();
            for (int k = 0; k < joyRead.Length; k++) joyRead[k] = false;
            for (int i = 0; i < b.Length; i++)
            {
                bool d;
                if (b[i].Joy == JoyInput.AnyBind)
                {
                    // v4.4: qualquer volante ou controle conectado
                    d = false;
                    for (int dev = 0; dev < JoyInput.MaxDevices && !d; dev++) d = JoyDown(dev, b[i].Code);
                }
                else if (b[i].Joy > 0) d = JoyDown(b[i].Joy - 1, b[i].Code);
                else d = mods == b[i].Mods && IsDown((int)b[i].Key);
                if (d && !was[i] && primed) Fire(b[i].Id);
                was[i] = d;
            }
            primed = true;
        }

        /// <summary>Lê o dispositivo uma vez por passo (os desligados só a cada ~2 s) e diz se o código está apertado.</summary>
        bool JoyDown(int dev, int code)
        {
            if (!joyRead[dev])
            {
                joyRead[dev] = true;
                if (joyRetry[dev] > 0) { joyRetry[dev]--; joyOk[dev] = false; }
                else { joyOk[dev] = ReadJoy(dev, out joyB[dev], out joyP[dev]); if (!joyOk[dev]) joyRetry[dev] = 200; }
            }
            return joyOk[dev] && JoyInput.Down(joyB[dev], joyP[dev], code);
        }

        void Loop()
        {
            while (!stop)
            {
                if (!active) { primed = false; wake.WaitOne(); continue; }
                Step();
                Thread.Sleep(10); // ~100 leituras por segundo: pega até toque rápido
            }
        }

        public void Dispose() { stop = true; wake.Set(); }
    }
}
