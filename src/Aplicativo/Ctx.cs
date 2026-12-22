using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>Tudo o que um widget precisa para desenhar um quadro.</summary>
    public sealed class Ctx
    {
        public SharedMemory D;
        public Tracker T;
        public Config Cfg;
        public bool Connected;     // memória compartilhada aberta e viva
        public bool Demo;
        public bool Locked = true;
        public double Time;        // relógio do app (s)
        public BModel B;           // modelo da transmissão (widgets de TV)
    }
}
