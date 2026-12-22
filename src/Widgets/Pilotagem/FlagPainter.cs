using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    // ------------------------------------------------------------------ BANDEIRAS
    public sealed class FlagPainter : Painter
    {
        const float H = 36, BLOCK = 42;
        public FlagPainter() : base("bandeira", "Bandeira", 0.40f, 0.22f) { Hz = 6; }

        bool Content(Ctx c, out string text, out Color col)
        {
            SharedMemory d = c.D;
            text = null; col = Theme.Yellow;
            Color white = Color.FromArgb(236, 236, 236), blue = Color.FromArgb(40, 110, 240);
            // com o widget Punições ligado (v2.4), drive-through, stop & go, advertência e bandeira preta ficam só nele
            bool semWidget = !c.Cfg.GetB("punicoes", "ativo", true);
            if (semWidget && d.mPitSchedule == SM.PITSCHED_DRIVE_THROUGH) { text = "PUNIÇÃO · DRIVE-THROUGH"; col = Theme.Orange; return true; }
            if (semWidget && d.mPitSchedule == SM.PITSCHED_STOP_GO) { text = "PUNIÇÃO · STOP & GO"; col = Theme.Orange; return true; }
            switch (d.mYellowFlagState)
            {
                case 1: text = "FCY ACIONADO"; break;
                case 2: text = "FCY · BOX FECHADO"; break;
                case 3: text = "FCY · BOX SÓ NA VOLTA DO LÍDER"; break;
                case 4: case 5: text = "FCY · BOX ABERTO"; break;
                case 6: text = "FCY · ÚLTIMA VOLTA"; break;
                case 7: text = "RELARGADA"; col = Theme.Green; return true;
                case 8: text = "CORRIDA INTERROMPIDA"; col = Theme.Red; return true;
            }
            if (text != null) return true;
            switch (d.mHighestFlagColour)
            {
                case SM.FLAG_BLUE: text = "AZUL · DEIXE PASSAR"; col = blue; break;
                case SM.FLAG_YELLOW: text = "AMARELA"; break;
                case SM.FLAG_DOUBLE_YELLOW: text = "AMARELA DUPLA"; break;
                case SM.FLAG_RED: text = "VERMELHA"; col = Theme.Red; break;
                case SM.FLAG_BLACK: if (semWidget) { text = "BANDEIRA PRETA"; col = Color.Black; } break;
                case SM.FLAG_BLACK_AND_WHITE: if (semWidget) { text = "ADVERTÊNCIA"; col = white; } break;
                case SM.FLAG_BLACK_ORANGE_CIRCLE: text = "PROBLEMA MECÂNICO · BOX"; col = Theme.Orange; break;
                case SM.FLAG_WHITE_SLOW_CAR: text = "CARRO LENTO À FRENTE"; col = white; break;
                case SM.FLAG_WHITE_FINAL_LAP: text = "ÚLTIMA VOLTA"; col = white; break;
                case SM.FLAG_CHEQUERED: text = "BANDEIRADA"; col = white; break;
            }
            return text != null;
        }

        public override bool HasContent(Ctx c)
        {
            string t; Color col;
            return Content(c, out t, out col);
        }

        string Shown(Ctx c, out Color col, out bool real)
        {
            string t;
            real = Content(c, out t, out col);
            if (!real) { t = "BANDEIRA (exemplo)"; col = Theme.Yellow; }
            return t;
        }

        public override SizeF Measure(Ctx c)
        {
            Color col; bool real;
            return new SizeF((float)Math.Ceiling(BLOCK + 16 + Theme.Measure(Shown(c, out col, out real), Theme.SB(15.5f)) + 18), H);
        }

        public override void Paint(Graphics g, Ctx c)
        {
            Color col; bool real;
            string t = Shown(c, out col, out real);
            if (!real && c.Locked) return;
            SizeF sz = Measure(c);
            Theme.Panel(g, sz.Width, H);
            // bloco com a cor da bandeira (quadriculado na bandeirada); pisca enquanto a bandeira vale
            bool dimPhase = real && ((int)(c.Time * 3)) % 2 == 1;
            using (GraphicsPath block = new GraphicsPath())
            {
                // bloco com os cantos da esquerda arredondados, acompanhando o painel
                block.AddArc(0, 0, 20, 20, 180, 90);
                block.AddLine(10, 0, BLOCK, 0);
                block.AddLine(BLOCK, 0, BLOCK, H);
                block.AddLine(BLOCK, H, 10, H);
                block.AddArc(0, H - 20, 20, 20, 90, 90);
                block.CloseFigure();
                if (t == "BANDEIRADA")
                {
                    Region old = g.Clip;
                    g.SetClip(block, CombineMode.Intersect);
                    float q = H / 4f;
                    for (int a = 0; a * q < BLOCK; a++) for (int b = 0; b < 4; b++)
                        Theme.Fill(g, (a + b) % 2 == 0 ? Color.White : Color.FromArgb(20, 20, 22), a * q, b * q, Math.Min(q, BLOCK - a * q), q);
                    g.Clip = old;
                }
                else g.FillPath(Theme.B(dimPhase ? Theme.WithAlpha(col, 150) : col), block);
            }
            Theme.Txt(g, t, Theme.SB(15.5f), real ? Theme.Text : Theme.Dim, BLOCK + 16, 0, sz.Width - BLOCK - 20, H + 1, -1);
        }
    }
}
