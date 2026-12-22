using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ CARRO (motor e danos)
    public sealed class CarPainter : Painter
    {
        const float H = 39, CH = 27;
        public CarPainter() : base("carro", "Motor e danos", 0.80f, 0.455f) { Hz = 2; }

        struct Item { public string Text; public int Level; } // 0 = aviso leve, 1 = atenção, 2 = grave

        /// <summary>Só o que saiu do normal: temperatura perto do limite e dano acima de 0,5%.</summary>
        List<Item> Items(Ctx c)
        {
            SharedMemory d = c.D;
            List<Item> l = new List<Item>();
            float wmax = c.Cfg.GetF(Key, "agua_max", 105), omax = c.Cfg.GetF(Key, "oleo_max", 125);
            if (d.mWaterTempCelsius > wmax - 5) l.Add(new Item { Text = "ÁGUA " + (int)Math.Round(d.mWaterTempCelsius) + "°", Level = d.mWaterTempCelsius > wmax ? 2 : 1 });
            if (d.mOilTempCelsius > omax - 5) l.Add(new Item { Text = "ÓLEO " + (int)Math.Round(d.mOilTempCelsius) + "°", Level = d.mOilTempCelsius > omax ? 2 : 1 });
            float susp = 0, brake = 0;
            for (int k = 0; k < 4; k++) { susp = Math.Max(susp, d.mSuspensionDamage[k]); brake = Math.Max(brake, d.mBrakeDamage[k]); }
            string[] nm = { "MOTOR", "AERO", "SUSP.", "FREIOS" };
            float[] v = { d.mEngineDamage, d.mAeroDamage, susp, brake };
            for (int k = 0; k < 4; k++)
                if (v[k] >= 0.005f) l.Add(new Item { Text = nm[k] + " " + (int)Math.Round(Math.Min(1, v[k]) * 100) + "%", Level = v[k] < 0.25f ? 0 : (v[k] < 0.6f ? 1 : 2) });
            return l;
        }

        public override bool HasContent(Ctx c) { return Items(c).Count > 0; }

        static Font F(int level) { return level > 0 ? Theme.SB(14) : Theme.S(14); }

        public override SizeF Measure(Ctx c)
        {
            List<Item> l = Items(c);
            if (l.Count == 0) return new SizeF(250, H);
            float w = 6;
            foreach (Item it in l) w += Theme.Measure(it.Text, F(it.Level)) + 22 + 6;
            return new SizeF((float)Math.Ceiling(w), H);
        }

        public override void Paint(Graphics g, Ctx c)
        {
            List<Item> l = Items(c);
            SizeF sz = Measure(c);
            if (l.Count == 0)
            {
                if (c.Locked) return;
                Theme.Panel(g, sz.Width, H);
                Theme.Txt(g, "Motor e danos: sem alertas", Theme.S(13.5f), Theme.Dim, 0, 0, sz.Width, H, 0);
                return;
            }
            Theme.Panel(g, sz.Width, H);
            float x = 6;
            foreach (Item it in l)
            {
                float w = Theme.Measure(it.Text, F(it.Level)) + 22;
                Color bg = it.Level == 0 ? Color.FromArgb(18, 255, 255, 255) : Theme.WithAlpha(it.Level == 1 ? Theme.Yellow : Theme.Red, 52);
                Color fg = it.Level == 0 ? Theme.Text : (it.Level == 1 ? Theme.Yellow : Color.FromArgb(255, 140, 140));
                Theme.Round(g, bg, x, 6, w, CH, 6);
                Theme.Txt(g, it.Text, F(it.Level), fg, x, 6, w, CH + 1, 0);
                x += w + 6;
            }
        }
    }
}
