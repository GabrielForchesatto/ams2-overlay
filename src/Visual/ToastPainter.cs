using System;
using System.Drawing;

namespace AMS2Overlay
{
    /// <summary>
    /// Aviso rápido no alto da tela quando um atalho muda algo ("Widgets ocultos", "Demonstração ligada"...).
    /// Ideia tirada dos overlays do mercado: todo comando tem retorno visual, mesmo com o jogo pausado e os widgets
    /// escondidos. Janela própria, sem foco e com clique passando; só é desenhada enquanto aparece (~2 s).
    /// </summary>
    public sealed class ToastPainter : Painter
    {
        public string Text = "", Sub = "";
        public Color Color = Theme.Accent;

        public ToastPainter() : base("aviso", "Aviso", 0.5f, 0.06f) { Hz = 10; }

        public override SizeF Measure(Ctx c)
        {
            float w = Math.Max(Theme.Measure(Text, Theme.SB(17)), Sub.Length > 0 ? Theme.Measure(Sub, Theme.S(12.5f)) : 0) + 46;
            return new SizeF(Math.Max(240, w), Sub.Length > 0 ? 62 : 44);
        }

        public override void Paint(Graphics g, Ctx c)
        {
            SizeF s = Measure(c);
            Theme.Panel(g, s.Width, s.Height);
            Theme.Round(g, Color, 10, 10, 4, s.Height - 20, 2);
            Theme.Txt(g, Text, Theme.SB(17), Theme.Text, 24, 6, s.Width - 30, 30, -1);
            if (Sub.Length > 0) Theme.Txt(g, Sub, Theme.S(12.5f), Theme.Dim, 24, 35, s.Width - 30, 20, -1);
        }
    }
}
