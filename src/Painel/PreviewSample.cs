using System;
using System.Collections.Generic;
using System.Drawing;

namespace AMS2Overlay
{
    /// <summary>
    /// Corrida de exemplo só para a prévia do painel: tem a própria demonstração, os próprios widgets e o próprio estado
    /// da transmissão, então não mexe nos widgets da tela nem depende do jogo. Usa as opções do overlay.ini (compacta,
    /// volante...), para a prévia mostrar o widget como ele vai ficar. Widgets que só aparecem em certas situações
    /// (bandeira, alerta do carro, batalha, eventos, resultado) recebem uma situação de exemplo na hora de desenhar.
    /// </summary>
    sealed class PreviewSample
    {
        const double DT = 1 / 30.0, WARM = 130; // 130 s: já há volta completa, melhor volta, consumo e delta
        readonly DemoSource demo;
        readonly Tracker tr = new Tracker(null);
        readonly BroadcastState bs;
        readonly Ctx c;
        readonly Dictionary<string, Painter> ps = new Dictionary<string, Painter>();
        int step;
        double t;

        public PreviewSample(Config cfg, string baseDir, DemoTrack track)
        {
            demo = new DemoSource(track);
            bs = new BroadcastState(baseDir);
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
                if (step++ % 3 == 0) c.B = bs.Update(c.D, tr, c.Cfg, t, true);
                foreach (Painter p in ps.Values) p.Tick(c);
            }
        }

        bool exampleImprove;

        /// <summary>Desenha o widget na escala 1 com dados de exemplo. Nulo se não houver como mostrar.</summary>
        public Bitmap Draw(string key, float scale = 1f)
        {
            Painter p;
            if (!Ready || !ps.TryGetValue(key, out p) || c.D == null) return null;
            SharedMemory d = c.D;
            // bandeira e alerta do carro: situação de exemplo só durante o desenho
            var flag = d.mHighestFlagColour; float eng = d.mEngineDamage;
            List<BEvent> added = null;
            List<BPen> pens = null;
            bool results = false;
            try
            {
                if (key == "bandeira" && !p.HasContent(c)) d.mHighestFlagColour = SM.FLAG_BLUE;
                if (key == "carro" && !p.HasContent(c)) d.mEngineDamage = 0.12f;
                if (key == "tv_torre" && c.B != null && !c.B.Resultado)
                {
                    bs.ShowResults = true; results = true;
                    c.B = bs.Update(d, tr, c.Cfg, t, true);
                }
                if (key == "punicoes" && !p.HasContent(c)) PenaltyPainter.Example = true;
                if (key == "tv_punicoes" && c.B != null && !p.HasContent(c))
                {
                    pens = new List<BPen> {
                        new BPen { Nome = "J. Castellano", Tipo = "DT", Texto = "Drive-through pendente", Volta = 12 },
                        new BPen { Nome = "M. Okafor", Tipo = "ADV", Texto = "Advertência por conduta", Volta = 11 },
                        new BPen { Nome = "F. Queiroz", Tipo = "OK", Texto = "Cumpriu o stop & go", Volta = 8 } };
                    c.B.Punicoes.AddRange(pens);
                }
                if (key == "tv_eventos" && c.B != null && !p.HasContent(c))
                {
                    added = new List<BEvent> {
                        new BEvent { Id = 990001, Tipo = "volta_rapida", Titulo = "VOLTA MAIS RÁPIDA", Texto = "R. Albuquerque  1:30.100", Idade = 3 },
                        new BEvent { Id = 990002, Tipo = "ultrapassagem", Titulo = "ULTRAPASSAGEM  P4", Texto = "C. Brandt passa F. Queiroz", Idade = 1 } };
                    c.B.Eventos.AddRange(added);
                }
                if (key == "tv_volta_melhor" && c.B != null && c.B.VoltaMelhor == null && c.B.Lista.Count > 6)
                {
                    // v5.5: a corrida de exemplo é corrida, onde o alerta não aparece: exemplo montado só para a prévia
                    exampleImprove = true;
                    c.B.VoltaMelhor = new BImprove { I = c.B.Lista[6].I, Parcial = "1:03.210", Ganho = "-0.215", VsP1 = "+0.412", VsP1Tipo = "mais", Alvo = "PODE IR PARA P4" };
                }
                bool show = p.HasContent(c) || key == "tv_piloto"; // piloto em foco com "só 10 s": mostra mesmo assim
                return show ? OverlayWindow.Draw(p, c, scale) : null;
            }
            finally
            {
                d.mHighestFlagColour = flag; d.mEngineDamage = eng;
                if (added != null) foreach (BEvent e in added) c.B.Eventos.Remove(e);
                if (pens != null) foreach (BPen e in pens) c.B.Punicoes.Remove(e);
                PenaltyPainter.Example = false;
                if (exampleImprove) { c.B.VoltaMelhor = null; exampleImprove = false; }
                if (results) { bs.ShowResults = false; c.B = bs.Update(d, tr, c.Cfg, t, true); }
            }
        }
    }
}
