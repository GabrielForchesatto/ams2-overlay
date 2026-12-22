using System;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing;
using System.Runtime.InteropServices;

namespace AMS2Overlay
{
    /// <summary>
    /// Superfície de desenho de um widget, reaproveitada entre quadros.
    /// Desenha direto numa seção DIB de 32 bits pré-multiplicada, o formato que o UpdateLayeredWindow consome:
    /// nada é alocado nem copiado por quadro. Também compara com o quadro anterior para não reenviar à tela
    /// uma imagem idêntica (menos trabalho para o compositor do Windows).
    /// Legacy = caminho antigo (bitmap novo + GetHbitmap a cada quadro), mantido só para a medição comparativa.
    /// </summary>
    public sealed class FrameSurface : IDisposable
    {
        public static bool Legacy;

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr memset(IntPtr dst, int v, UIntPtr n);
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern int memcmp(IntPtr a, IntPtr b, UIntPtr n);
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr memcpy(IntPtr dst, IntPtr src, UIntPtr n);

        IntPtr memDC, dib, oldObj, bits, prev;
        Bitmap bmp, legacyBmp;
        Graphics g;
        bool prevValid;
        public int Width { get; private set; }
        public int Height { get; private set; }
        /// <summary>DC com a imagem atual selecionada (fonte do UpdateLayeredWindow).</summary>
        public IntPtr Hdc { get { return memDC; } }

        void Ensure(int w, int h)
        {
            if (bmp != null && w == Width && h == Height) return;
            Free();
            BITMAPINFOHEADER bi = new BITMAPINFOHEADER { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32, biCompression = 0 };
            memDC = CreateCompatibleDC(IntPtr.Zero);
            dib = CreateDIBSection(memDC, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero) throw new OutOfMemoryException("CreateDIBSection falhou");
            oldObj = SelectObject(memDC, dib);
            bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
            g = Graphics.FromImage(bmp);
            Theme.Prepare(g);
            prev = Marshal.AllocHGlobal(w * h * 4);
            prevValid = false;
            Width = w; Height = h;
        }

        /// <summary>Desenha o widget. Devolve false se a imagem saiu idêntica à do quadro anterior.</summary>
        public bool Render(Painter p, Ctx c, float scale)
        {
            SizeF s = p.Measure(c);
            float top = c.Locked ? 0 : OverlayWindow.STRIP;
            int w = Math.Max(1, (int)Math.Ceiling(s.Width * scale)), h = Math.Max(1, (int)Math.Ceiling((s.Height + top) * scale));
            if (Legacy)
            {
                if (legacyBmp != null) legacyBmp.Dispose();
                legacyBmp = OverlayWindow.Draw(p, c, scale);
                Width = legacyBmp.Width; Height = legacyBmp.Height;
                return true;
            }
            Ensure(w, h);
            UIntPtr n = (UIntPtr)(uint)(w * h * 4);
            memset(bits, 0, n);
            g.ResetTransform();
            g.ResetClip();
            OverlayWindow.DrawContent(g, p, c, s, top, scale);
            g.Flush(FlushIntention.Sync);
            if (prevValid && memcmp(bits, prev, n) == 0) return false;
            memcpy(prev, bits, n);
            prevValid = true;
            return true;
        }

        /// <summary>Só para a medição: o custo que o caminho antigo tinha para entregar a imagem.</summary>
        public void SimulatePresent()
        {
            if (!Legacy || legacyBmp == null) return;
            IntPtr hb = legacyBmp.GetHbitmap(Color.FromArgb(0));
            DeleteObject(hb);
        }

        /// <summary>Força o próximo Render a contar como mudança (ex.: janela recriada).</summary>
        public void Invalidate() { prevValid = false; }

        void Free()
        {
            if (g != null) { g.Dispose(); g = null; }
            if (bmp != null) { bmp.Dispose(); bmp = null; }
            if (memDC != IntPtr.Zero)
            {
                if (oldObj != IntPtr.Zero) SelectObject(memDC, oldObj);
                DeleteDC(memDC);
                memDC = IntPtr.Zero; oldObj = IntPtr.Zero;
            }
            if (dib != IntPtr.Zero) { DeleteObject(dib); dib = IntPtr.Zero; }
            if (prev != IntPtr.Zero) { Marshal.FreeHGlobal(prev); prev = IntPtr.Zero; }
            bits = IntPtr.Zero;
            Width = Height = 0;
        }

        public void Dispose()
        {
            Free();
            if (legacyBmp != null) { legacyBmp.Dispose(); legacyBmp = null; }
        }
    }
}
