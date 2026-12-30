using System.Collections.Generic;

namespace AMS2Overlay
{
    /// <summary>
    /// Layout padrão (v4.3): o do autor no prod em 16/11 (QHD 2560 x 1440), com a posição em fração da tela para valer
    /// em qualquer resolução. Vale para quem instala do zero, para "Padrão" e para "Restaurar este widget". Quem já tem
    /// overlay.ini continua com as próprias posições.
    /// </summary>
    static class DefaultLayout
    {
        sealed class D
        {
            public readonly float X, Y, Scale; public readonly bool On; public readonly int Width, Height;
            public D(float x, float y, bool on, float scale, int width, int height) { X = x; Y = y; On = on; Scale = scale; Width = width; Height = height; }
        }

        static readonly Dictionary<string, D> Map = new Dictionary<string, D> {
            { "relativo", new D(0.0016f, 0.7500f, false, 1.2f, 100, 100) },
            { "classificacao", new D(0.0000f, 0.0590f, true, 0.85f, 100, 100) },
            { "pedais", new D(0.3887f, 0.6174f, true, 1.1f, 140, 100) },
            { "painel", new D(0.8488f, 0.8785f, true, 0.95f, 100, 100) },
            { "pneus", new D(0.8512f, 0.6188f, false, 1f, 100, 100) },
            { "combustivel", new D(0.8578f, 0.7056f, false, 1f, 100, 100) },
            { "delta", new D(0.8180f, 0.2889f, true, 0.95f, 100, 100) },
            { "sessao", new D(0.0000f, 0.0000f, true, 1f, 100, 100) },
            { "bandeira", new D(0.4566f, 0.4271f, false, 1f, 100, 100) },
            { "carro", new D(0.8508f, 0.4458f, false, 1.15f, 100, 100) },
            { "punicoes", new D(0.8227f, 0.6021f, true, 1f, 100, 100) },
            { "paginas", new D(0.0000f, 0.7986f, true, 1f, 100, 100) },
        };

        /// <summary>Põe no widget a posição, o liga/desliga, o tamanho e a largura/altura padrão.</summary>
        public static void Apply(Painter p)
        {
            D d;
            if (!Map.TryGetValue(p.Key, out d)) return;
            p.DefX = d.X; p.DefY = d.Y; p.DefOn = d.On; p.DefScale = d.Scale; p.DefWidth = d.Width; p.DefHeight = d.Height;
        }
    }
}
