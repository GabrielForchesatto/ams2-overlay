using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AMS2Overlay
{
    sealed partial class App
    {
        /// <summary>
        /// A demonstração da transmissão não sobrevive a um reinício: se o overlay.ini ficou marcado (fechado ou trocado no
        /// meio dela), volta ao modo e à demonstração de antes. Devolve true se desfez.
        /// </summary>
        internal static bool RecoverFromTvDemo(Config cfg)
        {
            if (!cfg.GetB("geral", "demo_tv", false)) return false;
            cfg.Set("geral", "modo", cfg.Get("geral", "demo_tv_modo", "piloto") == "transmissao" ? "transmissao" : "piloto");
            cfg.Set("geral", "demo", cfg.GetB("geral", "demo_tv_demo", false));
            cfg.Set("geral", "demo_tv", false);
            cfg.Save();
            return true;
        }

        /// <summary>Demonstração da transmissão ligada (e não desfeita por fora, desligando a demo ou trocando de modo).</summary>
        internal bool TvDemo { get { return tvDemo && demoMode && Mode == "transmissao"; } }

        /// <summary>
        /// Demonstração da transmissão: liga de uma vez a corrida falsa e o modo TV, com a câmera trocando de carro e o
        /// resultado aparecendo a cada minuto. Ao encerrar, volta ao modo e à demonstração que estavam antes.
        /// </summary>
        internal void SetTvDemo(bool on)
        {
            if (on == TvDemo) return;
            if (on)
            {
                tvDemoPrevMode = Mode; tvDemoPrevDemo = demoMode;
                // marca no overlay.ini: se o overlay reiniciar no meio, ele volta ao que era antes em vez de ficar na demonstração
                cfg.Set("geral", "demo_tv", true);
                cfg.Set("geral", "demo_tv_modo", tvDemoPrevMode);
                cfg.Set("geral", "demo_tv_demo", tvDemoPrevDemo);
                SetDemo(true);   // corrida nova...
                demo.StartTv();  // ...já depois da 1ª volta, com câmera de TV, pelotão junto e paradas nos boxes
                tvDemo = true; tvDemoStart = sw.Elapsed.TotalSeconds; tvDemoResPhase = false;
                SetMode("transmissao");
            }
            else
            {
                tvDemo = false;
                cfg.Set("geral", "demo_tv", false);
                if (bstate != null) bstate.ShowResults = false;
                SetMode(tvDemoPrevMode ?? "piloto");
                SetDemo(tvDemoPrevDemo); // se já estava em demonstração, recomeça uma corrida limpa (câmera no jogador)
            }
            Refresh();
        }

        /// <summary>
        /// Pista da demonstração: a que está aberta no jogo ou, sem ele, a última em que o overlay viu o jogo, desde que o
        /// traçado dela já tenha sido aprendido (mapas\). Sem isso, a demonstração usa o traçado inventado.
        /// </summary>
        internal DemoTrack StageTrack()
        {
            string loc = "", vari = ""; float len = 0;
            SharedMemory r = reader.Connected ? reader.Data : null;
            if (r != null && r.mTrackLength > 200) { r.TrackParts(out loc, out vari); len = r.mTrackLength; }
            string sLoc = cfg.Get("geral", "ultima_pista_local", ""), sVar = cfg.Get("geral", "ultima_pista_variacao", "");
            float sLen = cfg.GetF("geral", "ultima_pista_comprimento", 0);
            if (loc.Length == 0) { loc = sLoc; vari = sVar; len = sLen; }
            // ritmo: melhor volta vista nessa pista com a categoria (se a pista é a mesma que está guardada)
            float lap = loc == sLoc && vari == sVar && Math.Abs(len - sLen) < 1 ? cfg.GetF("geral", "ultima_pista_volta", 0) : 0;
            return DemoTrack.Load(Path.Combine(baseDir, "mapas"), loc, vari, len, lap);
        }

        string lastTrackKey;
        float lastBestSaved;
        double lastRemember;
        /// <summary>
        /// Guarda no overlay.ini a última pista em que o jogo esteve, com a categoria e a melhor volta vista nela (qualquer
        /// carro): a demonstração roda nessa pista e nesse ritmo, mesmo sem o jogo aberto.
        /// </summary>
        void RememberTrack(SharedMemory d)
        {
            if (d.mTrackLength < 200) return;
            string loc, vari; d.TrackParts(out loc, out vari);
            if (loc.Length == 0) return;
            string cls = SM.Str(d.mCarClassName);
            string k = loc + "|" + vari + "|" + ((int)Math.Round(d.mTrackLength)).ToString(CultureInfo.InvariantCulture) + "|" + cls;
            if (k != lastTrackKey)
            {
                lastTrackKey = k;
                bool same = cfg.Get("geral", "ultima_pista_local", "") == loc && cfg.Get("geral", "ultima_pista_variacao", "") == vari &&
                            Math.Abs(cfg.GetF("geral", "ultima_pista_comprimento", 0) - d.mTrackLength) < 1 && cfg.Get("geral", "ultima_pista_categoria", "") == cls;
                if (!same)
                {
                    cfg.Set("geral", "ultima_pista_local", loc);
                    cfg.Set("geral", "ultima_pista_variacao", vari);
                    cfg.Set("geral", "ultima_pista_comprimento", d.mTrackLength);
                    cfg.Set("geral", "ultima_pista_categoria", cls);
                    cfg.Set("geral", "ultima_pista_volta", 0f); // pista ou categoria nova: ritmo começa do zero
                    cfg.Save();
                }
                lastBestSaved = cfg.GetF("geral", "ultima_pista_volta", 0);
            }
            float best = -1;
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < n; i++) { float b = d.mFastestLapTimes[i]; if (b > 20 && (best < 0 || b < best)) best = b; }
            if (best > 0 && (lastBestSaved <= 0 || best < lastBestSaved - 0.05f))
            {
                lastBestSaved = best;
                cfg.Set("geral", "ultima_pista_volta", best);
                cfg.Save();
            }
        }

        internal void SetDemo(bool v)
        {
            demoMode = v;
            demo = v ? new DemoSource(StageTrack()) : null;
            if (v) demoTracker.SessionKey = "";
            cfg.Set("geral", "demo", v);
            cfg.Save();
            Refresh();
        }
    }
}
