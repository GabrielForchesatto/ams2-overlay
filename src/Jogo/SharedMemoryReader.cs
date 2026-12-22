using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>Lê a memória compartilhada "$pcars2$" do AMS2 de forma consistente (número de sequência).</summary>
    public sealed class SharedMemoryReader : IDisposable
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr OpenFileMapping(uint access, bool inherit, string name);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr MapViewOfFile(IntPtr h, uint access, uint hi, uint lo, UIntPtr bytes);
        [DllImport("kernel32.dll")]
        static extern bool UnmapViewOfFile(IntPtr p);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
        const uint FILE_MAP_READ = 4;

        IntPtr hMap = IntPtr.Zero, view = IntPtr.Zero;
        readonly byte[] buf = new byte[SharedMemory.Size];
        GCHandle pin;
        readonly int seqOff = (int)Marshal.OffsetOf(typeof(SharedMemory), "mSequenceNumber");
        DateTime nextTry = DateTime.MinValue;
        DateTime lastChange = DateTime.MinValue;
        uint lastSeq = 0xFFFFFFFF;

        public SharedMemory Data = SharedMemory.CreateEmpty();
        public bool Connected { get { return view != IntPtr.Zero; } }
        /// <summary>Dados mudaram nos últimos 2 s.</summary>
        public bool Live { get; private set; }
        public bool Fresh { get; private set; }
        /// <summary>O jogo publica só "$pcars$" (opção Memória compartilhada = Project CARS 1).</summary>
        public bool WrongFormat { get; private set; }

        public SharedMemoryReader() { pin = GCHandle.Alloc(buf, GCHandleType.Pinned); }

        void Open()
        {
            if (DateTime.Now < nextTry) return;
            nextTry = DateTime.Now.AddSeconds(1);
            IntPtr h = OpenFileMapping(FILE_MAP_READ, false, SM.MAP_NAME);
            if (h == IntPtr.Zero)
            {
                // O jogo pode estar publicando no formato antigo (Project CARS 1), que este overlay não lê.
                IntPtr old = OpenFileMapping(FILE_MAP_READ, false, "$pcars$");
                WrongFormat = old != IntPtr.Zero;
                if (old != IntPtr.Zero) CloseHandle(old);
                return;
            }
            WrongFormat = false;
            IntPtr v = MapViewOfFile(h, FILE_MAP_READ, 0, 0, UIntPtr.Zero);
            if (v == IntPtr.Zero) { CloseHandle(h); return; }
            hMap = h; view = v;
            lastChange = DateTime.Now;
            lastSeq = 0xFFFFFFFF;
        }

        void Close()
        {
            if (view != IntPtr.Zero) UnmapViewOfFile(view);
            if (hMap != IntPtr.Zero) CloseHandle(hMap);
            view = hMap = IntPtr.Zero;
            Live = false;
        }

        /// <summary>Atualiza Data. Retorna true se há dados novos.</summary>
        public bool Read()
        {
            Fresh = false;
            if (view == IntPtr.Zero) Open();
            if (view == IntPtr.Zero) { Live = false; return false; }

            bool ok = false;
            uint s1 = 0;
            for (int attempt = 0; attempt < 6 && !ok; attempt++)
            {
                s1 = (uint)Marshal.ReadInt32(view, seqOff);
                if ((s1 & 1) != 0) continue; // jogo escrevendo
                Marshal.Copy(view, buf, 0, buf.Length);
                uint s2 = BitConverter.ToUInt32(buf, seqOff);
                ok = s1 == s2;
            }
            if (!ok) return false;

            if (s1 != lastSeq)
            {
                lastSeq = s1;
                lastChange = DateTime.Now;
                Marshal.PtrToStructure(pin.AddrOfPinnedObject(), Data);
                Fresh = true;
            }
            double idle = (DateTime.Now - lastChange).TotalSeconds;
            Live = idle < 2.0;
            // Jogo fechado: o mapeamento só continua existindo porque nós o seguramos. Solta e tenta de novo.
            if (idle > 5.0) Close();
            return Fresh;
        }

        public void Dispose()
        {
            Close();
            if (pin.IsAllocated) pin.Free();
        }
    }
}
