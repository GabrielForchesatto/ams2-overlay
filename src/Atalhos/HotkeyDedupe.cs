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
    /// Com o AMS2 na frente, o mesmo aperto pode chegar duas vezes: pelo registro do Windows (se o jogo deixar passar)
    /// e pela leitura direta. Vale o primeiro; o da outra origem é ignorado se a hora do aperto ficar a menos de 300 ms.
    /// </summary>
    sealed class HotkeyDedupe
    {
        public const int WindowMs = 300;
        readonly Dictionary<int, int> lastReg = new Dictionary<int, int>(), lastPoll = new Dictionary<int, int>();

        public bool Accept(int id, bool polled, int time)
        {
            int other;
            if ((polled ? lastReg : lastPoll).TryGetValue(id, out other))
            {
                int diff = unchecked(time - other); // aguenta a virada do relógio do Windows
                if (diff > -WindowMs && diff < WindowMs) return false;
            }
            (polled ? lastPoll : lastReg)[id] = time;
            return true;
        }
    }
}
