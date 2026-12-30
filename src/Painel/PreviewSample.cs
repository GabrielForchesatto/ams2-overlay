using System;
using System.Collections.Generic;
using System.Drawing;

namespace AMS2Overlay
{
    /// <summary>
    /// Corrida de exemplo só para a prévia do painel: tem a própria demonstração, e os próprios widgets,
    /// então não mexe nos widgets da tela nem depende do jogo. Usa as opções do overlay.ini (compacta,
    /// volante...), para a prévia mostrar o widget como ele vai ficar. Widgets que só aparecem em certas situações
    /// (bandeira, alerta do carro, punição) recebem uma situação de exemplo na hora de desenhar.
    /// </summary>
    sealed class PreviewSample
    {
        const double DT = 1 / 30.0, WARM = 130; // 130 s: já há volta completa, melhor volta, consumo e delta
        readonly DemoSource demo;
        readonly Tracker tr = new Tracker(null);
        readonly Ctx c;
        readonly Dictionary<string, Painter> ps = new Dictionary<string, Painter>();
        double t;

        public PreviewSample(Config cfg, DemoTrack track)
        {
            demo = new DemoSource(track);
            c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            foreach (Painter p in Program.AllPainters()) ps[p.Key] = p;
        }

        public bool Ready { get { return t >= WARM; } }

        /// <summary>Anda a corrida de exemplo (no máximo "seconds"); devolve quanto andou.</summary>
        public void Advance(double seconds)
        {
            for (int n = (int)Math.Ceiling(seconds / DT); n > 0; n--)
            {
                c.D = demo.Step(DT);
                t += DT; c.Time = t;
                tr.Update(c.D, DT, true);
                foreach (Painter p in ps.Values) p.Tick(c);
            }
        }

        /// <summary>Desenha o widget na escala 1 com dados de exemplo. Nulo se não houver como mostrar.</summary>
        public Bitmap Draw(string key, float scale = 1f)
        {
            Painter p;
            if (!Ready || !ps.TryGetValue(key, out p) || c.D == null) return null;
            SharedMemory d = c.D;
            // bandeira e alerta do carro: situação de exemplo só durante o desenho
            var flag = d.mHighestFlagColour; float eng = d.mEngineDamage;
            try
            {
                if (key == "bandeira" && !p.HasContent(c)) d.mHighestFlagColour = SM.FLAG_BLUE;
                if (key == "carro" && !p.HasContent(c)) d.mEngineDamage = 0.12f;
                if (key == "punicoes" && !p.HasContent(c)) PenaltyPainter.Example = true;
                return p.HasContent(c) ? OverlayWindow.Draw(p, c, scale) : null;
            }
            finally
            {
                d.mHighestFlagColour = flag; d.mEngineDamage = eng;
                PenaltyPainter.Example = false;
            }
        }
    }
}
