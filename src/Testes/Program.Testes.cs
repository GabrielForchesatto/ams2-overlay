using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Security.Cryptography;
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
    static partial class Program
    {
        static void SelfTest(string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SizeOf(SharedMemory) = " + SharedMemory.Size);
            sb.AppendLine("SizeOf(ParticipantInfo) = " + Marshal.SizeOf(typeof(ParticipantInfo)));
            string[] fields = { "mUnfilteredThrottle", "mCarName", "mLapsInEvent", "mTrackLength", "mLapInvalidated", "mBestLapTime",
                                "mSpeed", "mTyreTemp", "mSequenceNumber", "mCurrentSector1Times", "mTyreCompound", "mSessionDuration",
                                "mTyreTempLeft", "mErsAutoModeEnabled", "mClutchTemp", "mYellowFlagState", "mSessionIsPrivate", "mLaunchStage" };
            foreach (string f in fields) sb.AppendLine(f + " @ " + Marshal.OffsetOf(typeof(SharedMemory), f));
            SharedMemoryReader r = new SharedMemoryReader();
            r.Read();
            sb.AppendLine("Jogo conectado: " + r.Connected);
            if (r.Connected)
            {
                SharedMemory d = r.Data;
                sb.AppendLine("mVersion=" + d.mVersion + " build=" + d.mBuildVersionNumber + " gameState=" + d.mGameState + " participants=" + d.mNumParticipants);
                sb.AppendLine("pista=" + d.Track() + " | exibida=" + d.TrackName() + " carro=" + SM.Str(d.mCarName) + " comprimento=" + d.mTrackLength);
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "clima: ar={0:0.0} pista={1:0.0} chuva={2:0.000} neve={3:0.000} vento={4:0.000} ventoX={5:0.000} ventoY={6:0.000} nuvens={7:0.000} rumo={8:0.000}",
                    d.mAmbientTemperature, d.mTrackTemperature, d.mRainDensity, d.mSnowDensity, d.mWindSpeed, d.mWindDirectionX, d.mWindDirectionY, d.mCloudBrightness,
                    d.mOrientation != null && d.mOrientation.Length > 1 ? d.mOrientation[1] : float.NaN));
            }
            r.Dispose();
            File.WriteAllText(path, sb.ToString());
        }

        /// <summary>Roda a corrida de demonstração e salva PNGs de cada widget (para conferir o visual).</summary>
        /// <summary>
        /// --paginas-teste pasta (v4.0): painel de páginas. Desenha cada página com a corrida de demonstração, confere a
        /// navegação (voltas, cima/baixo, lista de páginas), o texto dos botões do volante, a leitura com um volante
        /// simulado e mede o custo da leitura real (joyGetPosEx) em cada dispositivo deste PC.
        /// </summary>
        static void PagesTest(string dir)
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder(); int bad = 0;
            Action<string, bool> check = (what, ok) => { sb.AppendLine((ok ? "OK    " : "ERRO: ") + what); if (!ok) bad++; };
            Config cfg = new Config(Path.Combine(dir, "overlay.ini"));
            DemoSource demo = new DemoSource(); Tracker tr = new Tracker(null);
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0;
            for (int k = 0; k < 30 * 260; k++) { c.D = demo.Step(dt); t += dt; c.Time = t; tr.Update(c.D, dt, true); }
            MfdPainter p = new MfdPainter();

            // 1. uma imagem por página, na ordem da navegação
            List<string> seen = new List<string>();
            int w0 = 0, h0 = 0; bool sameSize = true;
            for (int k = 0; k < MfdPainter.AllPages.Length; k++)
            {
                string page = cfg.Get("paginas", "pagina", MfdPainter.AllPages[0]);
                seen.Add(page);
                p.Tick(c);
                using (Bitmap b = OverlayWindow.Draw(p, c, 1f))
                {
                    b.Save(Path.Combine(dir, (k + 1) + "_" + page + ".png"), ImageFormat.Png);
                    if (k == 0) { w0 = b.Width; h0 = b.Height; } else if (b.Width != w0 || b.Height != h0) sameSize = false;
                }
                MfdPainter.Nav(cfg, 1, 0);
            }
            check("página seguinte passa pelas 6: " + string.Join(", ", seen.ToArray()), string.Join(",", seen.ToArray()) == string.Join(",", MfdPainter.AllPages));
            check("depois da última, volta para a primeira", cfg.Get("paginas", "pagina", "") == MfdPainter.AllPages[0]);
            check("todas as páginas no mesmo tamanho (" + w0 + " x " + h0 + ")", sameSize);
            MfdPainter.Nav(cfg, -1, 0);
            check("página anterior, da primeira, vai para a última", cfg.Get("paginas", "pagina", "") == "estrategia");
            // 2. cima/baixo
            int g0 = cfg.GetI("paginas", "meta_voltas", 1);
            MfdPainter.Nav(cfg, 0, -1); MfdPainter.Nav(cfg, 0, -1);
            check("estratégia: cima duas vezes sobe a meta (" + g0 + " -> " + cfg.GetI("paginas", "meta_voltas", 1) + ")", cfg.GetI("paginas", "meta_voltas", 1) == g0 + 2);
            for (int k = 0; k < 9; k++) MfdPainter.Nav(cfg, 0, 1);
            check("estratégia: baixo para em 0", cfg.GetI("paginas", "meta_voltas", 1) == 0);
            using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "6b_estrategia_meta0.png"), ImageFormat.Png);
            cfg.Set("paginas", "pagina", "tempos");
            MfdPainter.Nav(cfg, 0, 1);
            check("tempos: baixo troca delta por tempos", !cfg.GetB("paginas", "tempos_delta", true));
            using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "2b_tempos_absolutos.png"), ImageFormat.Png);
            // 3. lista de páginas do ini
            cfg.Set("paginas", "lista", "combustivel, relativo, nada"); cfg.Set("paginas", "pagina", "pneus");
            MfdPainter.Nav(cfg, 1, 0);
            check("lista do ini (combustivel, relativo): página fora da lista cai na primeira e avança: " + cfg.Get("paginas", "pagina", ""), cfg.Get("paginas", "pagina", "") == "relativo");
            MfdPainter.Nav(cfg, 1, 0);
            check("lista do ini: dá a volta", cfg.Get("paginas", "pagina", "") == "combustivel");

            // 4. texto dos botões do volante
            int dev, code;
            check("Joy1:B5 lido e escrito igual", JoyInput.Parse("Joy1:B5", out dev, out code) && dev == 0 && code == 4 && JoyInput.Format(dev, code) == "Joy1:B5");
            check("Joy2:Cima lido (d-pad)", JoyInput.Parse("joy2:cima", out dev, out code) && dev == 1 && code == JoyInput.PovUp && JoyInput.Format(dev, code) == "Joy2:Cima");
            check("textos inválidos recusados", !JoyInput.Parse("Joy0:B1", out dev, out code) && !JoyInput.Parse("Joy1:B33", out dev, out code) && !JoyInput.Parse("Ctrl+Alt+L", out dev, out code) && !JoyInput.Parse("Joy1:", out dev, out code));
            check("mostra " + Hotkeys.Display("Joy1:Esq") + " / " + Hotkeys.Display("Joy3:B12"), Hotkeys.Display("Joy1:Esq") == "Volante 1 · d-pad esquerda" && Hotkeys.Display("Joy3:B12") == "Volante 3 · botão 12");
            check("d-pad: 0° é cima, 90° direita, 180° baixo, 270° esquerda; solto não é nada",
                  JoyInput.Down(0, 0, JoyInput.PovUp) && JoyInput.Down(0, 9000, JoyInput.PovRight) && JoyInput.Down(0, 18000, JoyInput.PovDown) && JoyInput.Down(0, 27000, JoyInput.PovLeft) &&
                  !JoyInput.Down(0, -1, JoyInput.PovUp) && !JoyInput.Down(0, 18000, JoyInput.PovUp));

            // 5. leitura com volante simulado: um aviso por aperto, teclado junto, volante desligado sem repetir consulta
            List<int> fired = new List<int>();
            KeyPoller kp = new KeyPoller(IntPtr.Zero, false);
            kp.Fire = id => fired.Add(id);
            kp.IsDown = vk => false;
            uint simB = 0; int simPov = -1; int reads = 0; bool plugged = true;
            kp.ReadJoy = (int dv, out uint bt, out int pv) => { reads++; bt = simB; pv = simPov; return plugged && dv == 0; };
            kp.SetBinds(new[] { new KeyPoller.Bind { Id = 8, Joy = 1, Code = JoyInput.PovRight }, new KeyPoller.Bind { Id = 9, Joy = 1, Code = JoyInput.PovLeft },
                                new KeyPoller.Bind { Id = 10, Joy = 1, Code = 4 }, new KeyPoller.Bind { Id = 11, Joy = 2, Code = 0 } });
            kp.Active = true;
            kp.Step(); // primeira leitura só anota
            simPov = 9000; kp.Step(); kp.Step(); kp.Step();
            simPov = -1; kp.Step();
            simPov = 27000; kp.Step(); simPov = -1; kp.Step();
            simB = 1u << 4; kp.Step(); kp.Step(); simB = 0; kp.Step();
            check("volante simulado: direita, esquerda e botão 5 dão um aviso cada (" + string.Join(",", fired.ConvertAll(x => x.ToString()).ToArray()) + ")", string.Join(",", fired.ConvertAll(x => x.ToString()).ToArray()) == "8,9,10");
            reads = 0; for (int k = 0; k < 100; k++) kp.Step();
            check("dispositivo que não existe (Joy2): consultado " + (reads - 100) + " vez em 100 leituras", reads - 100 <= 1);
            plugged = false; fired.Clear(); simB = 1u << 4;
            for (int k = 0; k < 50; k++) kp.Step();
            check("volante desligado: nenhum aviso", fired.Count == 0);

            // 5a. v4.4: "Joy*" = qualquer volante (padrão do painel de páginas)
            check("Joy*:Dir lido e escrito igual", JoyInput.Parse("Joy*:Dir", out dev, out code) && dev == JoyInput.AnyDev && code == JoyInput.PovRight && JoyInput.Format(dev, code) == "Joy*:Dir");
            check("mostra " + Hotkeys.Display("Joy*:Esq"), Hotkeys.Display("Joy*:Esq") == "Volante · d-pad esquerda");
            KeyPoller kpa = new KeyPoller(IntPtr.Zero, false);
            List<int> firedA = new List<int>();
            kpa.Fire = id => firedA.Add(id); kpa.IsDown = vk => false;
            int povDev = 2; int povA = -1;
            kpa.ReadJoy = (int dv, out uint bt, out int pv) => { bt = 0; pv = dv == povDev ? povA : -1; return dv <= 3; };
            kpa.SetBinds(new[] { new KeyPoller.Bind { Id = 8, Joy = JoyInput.AnyBind, Code = JoyInput.PovRight } });
            kpa.Active = true; kpa.Step();
            povA = 9000; kpa.Step(); kpa.Step(); povA = -1; kpa.Step();
            povDev = 0; povA = 9000; kpa.Step(); povA = -1; kpa.Step();
            check("qualquer volante: d-pad do volante 3 e depois do 1 dão um aviso cada (" + firedA.Count + ")", firedA.Count == 2);
            Config cfgHk = new Config(Path.Combine(Path.GetTempPath(), "ams2-hk-teste.ini"));
            check("padrões v4.4: travar Ctrl+Q, painel Nenhum, página seguinte Joy*:Dir",
                  Hotkeys.Get(cfgHk, Hotkeys.All[0]) == "Ctrl+Q" && Hotkeys.Get(cfgHk, Hotkeys.All[2]) == Hotkeys.None && Hotkeys.Get(cfgHk, Hotkeys.All[7]) == "Joy*:Dir");
            check("v5.1: trocar sigla / nome no Ctrl+S, sigla por padrão", Hotkeys.Get(cfgHk, Hotkeys.All[4]) == "Ctrl+S" && TvResultPainter.Siglas(cfgHk));
            check("atalhos só no jogo por padrão", !Hotkeys.Everywhere(cfgHk));

            // 5b. cores dos setores (v4.3): roxo só para o melhor da pista; seu melhor é verde
            SharedMemory sd = SharedMemory.CreateEmpty();
            sd.mNumParticipants = 3; sd.mViewedParticipantIndex = 0;
            for (int i = 0; i < 3; i++) sd.mParticipantInfo[i].mIsActive = true;
            sd.mFastestSector1Times[0] = 30.0f; sd.mFastestSector1Times[1] = 29.5f; sd.mFastestSector1Times[2] = 31.2f;
            sd.mFastestSector1Time = 30.0f; // como o jogo: o melhor setor do próprio jogador
            float tb = Painter.TrackBestSector(sd, 0);
            check("melhor setor da pista = o menor de todos os carros (" + tb.ToString("0.0", CultureInfo.InvariantCulture) + ")", Math.Abs(tb - 29.5f) < 0.001f);
            check("igualou o seu melhor, mas outro carro foi mais rápido: verde", DeltaPainter.SectorColor(30.0f, 30.0f, tb) == 1);
            check("mais rápido que todos: roxo", DeltaPainter.SectorColor(29.4f, 30.0f, tb) == 2);
            check("mais lento que o seu melhor: amarelo", DeltaPainter.SectorColor(30.3f, 30.0f, tb) == 0);
            sd.mParticipantInfo[1].mIsActive = false;
            check("carro que saiu da sessão não conta para o roxo", Math.Abs(Painter.TrackBestSector(sd, 0) - 30.0f) < 0.001f);

            // 5c. v4.5: volta de saída do box (o Delta não mostra "INVÁLIDA" nela)
            Tracker to = new Tracker(Path.Combine(Path.GetTempPath(), "ams2-saida-box-teste"));
            sd.mParticipantInfo[1].mIsActive = true;
            sd.mTrackLength = 3000; sd.mGameState = SM.GAME_INGAME_PLAYING;
            Func<uint, float, bool> step = (pit, tm) => { sd.mPitMode = pit; sd.mCurrentTime = tm; to.Update(sd, 0.1, true); return to.OutLap; };
            step(SM.PIT_IN_GARAGE, 1); bool garage = to.OutLap;
            bool exiting = step(SM.PIT_DRIVING_OUT_GARAGE, 2);
            bool outTrack = step(SM.PIT_NONE, 10);
            step(SM.PIT_NONE, 40); bool afterLine = step(SM.PIT_NONE, 1); // cruzou a linha: volta nova
            check("saída de box: parado na garagem não, saindo sim (" + exiting + "), na pista ainda sim (" + outTrack + "), volta seguinte não (" + afterLine + ")",
                  !garage && exiting && outTrack && !afterLine);
            // 5d. v5.2: setores do Piloto em foco (tempo do jogo, tempo correndo, 4 s depois da linha e o medido quando o jogo não muda)
            {
                SharedMemory ss = SharedMemory.CreateEmpty();
                ss.mNumParticipants = 2;
                List<int> ord = new List<int> { 0, 1 };
                string[] nms = new string[SM.MAX]; nms[0] = "Piloto A"; nms[1] = "Piloto B";
                SectorClock sc = new SectorClock();
                Action<double, int> at = (now, sec) => { ss.mParticipantInfo[0].mCurrentSector = sec; sc.Update(ss, now, ord, nms); };
                ss.mCurrentSector1Times[0] = -1; ss.mCurrentSector2Times[0] = -1; ss.mCurrentSector3Times[0] = -1; ss.mLastLapTimes[0] = -1;
                at(0, 0);
                ss.mCurrentSector1Times[0] = 28.412f; ss.mFastestSector1Times[0] = 28.412f; ss.mFastestSector1Times[1] = 29.0f;
                at(10, 1); at(12, 1);
                BSectors r1 = sc.Get(ss, 0, 12, ord);
                check("setores: S1 do jogo em roxo, S2 correndo, S3 com traço, volta = S1 + S2 correndo (" + string.Join(" ", r1.T) + " / " + string.Join(",", r1.Cor) + ")",
                      r1.T[0] == "28.412" && r1.Cor[0] == "roxo" && r1.T[1] == "2.0" && r1.Atual == 1 && r1.T[2] == "–" && r1.T[3] == "0:30.4");
                ss.mCurrentSector2Times[0] = 30.0f; ss.mFastestSector2Times[0] = 29.5f; ss.mFastestSector2Times[1] = 29.0f;
                at(40, 2);
                ss.mCurrentSector3Times[0] = 23.614f; ss.mFastestSector3Times[0] = 23.614f; ss.mFastestSector3Times[1] = 23.0f;
                ss.mLastLapTimes[0] = 82.026f; ss.mFastestLapTimes[0] = 82.026f; ss.mFastestLapTimes[1] = 81.5f;
                at(63.5, 0); at(64, 0);
                BSectors r2 = sc.Get(ss, 0, 64, ord);
                check("setores: cruzou a linha, os 4 tempos ficam (" + string.Join(" ", r2.T) + " / " + string.Join(",", r2.Cor) + ")",
                      r2.T[0] == "28.412" && r2.T[1] == "30.000" && r2.Cor[1] == "amarelo" && r2.T[2] == "23.614" && r2.Cor[2] == "verde" && r2.T[3] == "1:22.026" && r2.Cor[3] == "verde" && r2.Atual == -1);
                at(68, 0);
                BSectors r3 = sc.Get(ss, 0, 68, ord);
                check("setores: depois de 4 s começa a volta nova (" + string.Join(" ", r3.T) + ")", r3.T[0] == "4.5" && r3.Atual == 0 && r3.T[1] == "–" && r3.T[3] == "0:04.5");
                at(80, 1); at(80.5, 1);
                BSectors r4 = sc.Get(ss, 0, 80.5, ord);
                at(82, 1);
                BSectors r5 = sc.Get(ss, 0, 82, ord);
                check("setores: jogo sem tempo novo espera 1,5 s e usa o medido (" + r4.T[0] + " → " + r5.T[0] + ")", r4.T[0] == "–" && r5.T[0] == "16.500");
            }
            // 5d2. v5.5: diferença para o líder (corrida: o setor mais recente dele; fora da corrida: o melhor dele)
            {
                SharedMemory sl = SharedMemory.CreateEmpty();
                sl.mNumParticipants = 2;
                List<int> ordL = new List<int> { 1, 0 }; // o carro 1 lidera
                string[] nmL = new string[SM.MAX]; nmL[0] = "Foco"; nmL[1] = "Lider";
                SectorClock sk = new SectorClock();
                Action<double, int, int> atL = (now, s0, s1) => { sl.mParticipantInfo[0].mCurrentSector = s0; sl.mParticipantInfo[1].mCurrentSector = s1; sk.Update(sl, now, ordL, nmL); };
                for (int i = 0; i < 2; i++) { sl.mCurrentSector1Times[i] = -1; sl.mCurrentSector2Times[i] = -1; sl.mCurrentSector3Times[i] = -1; sl.mLastLapTimes[i] = -1; }
                atL(0, 0, 0);
                sl.mCurrentSector1Times[1] = 28.412f; atL(5, 0, 1);   // o líder fecha o S1
                sl.mCurrentSector1Times[0] = 28.712f; atL(6, 1, 1);   // o foco fecha o S1, 0,3 s mais lento
                BSectors rc = sk.Get(sl, 0, 6, ordL, true);
                check("líder (corrida): S1 +0.300 em vermelho, setor correndo e volta sem diferença (" + string.Join(" ", rc.Dif) + ")",
                      rc.Dif[0] == "+0.300" && rc.DifTipo[0] == "mais" && rc.Dif[1] == "–" && rc.Dif[3] == "–");
                sl.mFastestSector1Times[1] = 28.900f;
                BSectors rq = sk.Get(sl, 0, 6, ordL, false);
                check("líder (classificação): compara com o melhor S1 do líder (" + rq.Dif[0] + ")", rq.Dif[0] == "-0.188" && rq.DifTipo[0] == "menos");
                BSectors rl = sk.Get(sl, 1, 6, ordL, true);
                check("o próprio líder em foco: traço", rl.Dif[0] == "–");
            }
            // 5d3. v5.5: alerta de volta melhor (classificação)
            {
                SharedMemory sv = SharedMemory.CreateEmpty();
                sv.mNumParticipants = 3;
                List<int> ordV = new List<int> { 2, 1, 0 }; // P1 = carro 2, P2 = carro 1, P3 = carro 0
                string[] nmV = new string[SM.MAX]; nmV[0] = "C"; nmV[1] = "B"; nmV[2] = "A";
                sv.mFastestLapTimes[2] = 82.0f; sv.mFastestLapTimes[1] = 83.0f; sv.mFastestLapTimes[0] = 84.0f;
                sv.mFastestSector1Times[0] = 28.0f; sv.mFastestSector2Times[0] = 30.0f; sv.mFastestSector3Times[0] = 25.0f;
                sv.mFastestSector1Times[2] = 27.5f; sv.mFastestSector2Times[2] = 29.5f;
                for (int i = 0; i < 3; i++) { sv.mCurrentSector1Times[i] = -1; sv.mCurrentSector2Times[i] = -1; sv.mCurrentSector3Times[i] = -1; sv.mLastLapTimes[i] = -1; }
                SectorClock sv1 = new SectorClock();
                Action<double, int> atV = (now, s0) => { sv.mParticipantInfo[0].mCurrentSector = s0; sv1.Update(sv, now, ordV, nmV); };
                atV(0, 0);
                sv.mCurrentSector1Times[0] = 27.8f; atV(28, 1);
                check("volta melhor: ainda no setor 2, sem alerta", sv1.Improving(sv, ordV, false) == null);
                sv.mCurrentSector2Times[0] = 29.9f; atV(58, 2);
                SectorClock.Improve iv = sv1.Improving(sv, ordV, false);
                check("volta melhor: no setor 3 com S1+S2 0,3 s melhor, pode ir para P2, +0,7 do P1",
                      iv != null && iv.I == 0 && Math.Abs(iv.Gain + 0.3f) < 0.001f && iv.Target == 2 && iv.HasP1 && Math.Abs(iv.VsP1 - 0.7f) < 0.001f && !iv.Pole);
                check("volta melhor: na corrida não aparece", sv1.Improving(sv, ordV, true) == null);
                sv.mPitModes[0] = SM.PIT_DRIVING_INTO;
                check("volta melhor: entrando no box não aparece", sv1.Improving(sv, ordV, false) == null);
                sv.mPitModes[0] = SM.PIT_NONE;
                sv.mFastestSector3Times[0] = 24.0f; // projeção 81,7: mais rápido que o P1
                SectorClock.Improve ip = sv1.Improving(sv, ordV, false);
                check("volta melhor: projeção mais rápida que o P1 = pode fazer a pole", ip != null && ip.Target == 1 && ip.Pole);
            }
            // 5d4. v5.8: coluna Pun. da Classificação: a etiqueta mais grave primeiro, e o widget mais largo não sai da tela
            {
                PenaltyTracker.Car q = new PenaltyTracker.Car();
                string t0 = q.Tag; q.Warned = true; string t1 = q.Tag; q.Pending = "SG"; string t2 = q.Tag; q.Dsq = true; string t3 = q.Tag;
                check("punição: nada, advertência, stop & go e desclassificado, a mais grave vence (" + t1 + " " + t2 + " " + t3 + ")", t0 == "" && t1 == "ADV" && t2 == "SG" && t3 == "DSQ");
                check("coluna Pun.: widget na esquerda não se move", StandingsPainter.KeepOnScreen(0, 0, 2560, 1.133f, 1f) == 0);
                int nx = StandingsPainter.KeepOnScreen(1970, 0, 2560, 1.133f, 1f);
                check("coluna Pun.: encostado na direita recua até caber (1970 → " + nx + ")", nx < 1970 && nx + 578 * 1.133f <= 2560 && nx + 578 * 1.133f > 2557);
                check("coluna Pun.: quem já passava da borda fica onde estava", StandingsPainter.KeepOnScreen(2400, 0, 2560, 1.133f, 1f) == 2400);
            }
            // 5e. v5.3: trocar a câmera para um carro de outro modelo (o mCarName segue a câmera) não zera a sessão
            {
                SharedMemory sk = SharedMemory.CreateEmpty();
                sk.mTrackLength = 3600; sk.mNumParticipants = 2; sk.mSessionState = SM.SESSION_QUALIFY; sk.mGameState = SM.GAME_INGAME_PLAYING;
                for (int i = 0; i < 2; i++) sk.mParticipantInfo[i].mIsActive = true;
                Tracker tk = new Tracker(Path.Combine(Path.GetTempPath(), "ams2-camera-teste"));
                SM.SetStr(sk.mCarName, 0, 64, "Porsche 911 GT3 R"); sk.mViewedParticipantIndex = 0;
                tk.Update(sk, 0.1, true);
                string s0 = tk.SessionKey, c0 = tk.CarKey;
                SM.SetStr(sk.mCarName, 0, 64, "Nissan GT-R Nismo GT3"); sk.mViewedParticipantIndex = 1;
                tk.Update(sk, 0.1, true);
                check("câmera em outro modelo: a sessão continua e só o carro muda (" + c0 + " → " + tk.CarKey + ")", tk.SessionKey == s0 && tk.CarKey != c0);
                sk.mSessionState = SM.SESSION_RACE;
                tk.Update(sk, 0.1, true);
                check("sessão nova (classificação → corrida) ainda zera", tk.SessionKey != s0);
            }

            // 6. custo real da leitura neste PC (o overlay só lê os dispositivos que têm atalho, a cada 10 ms, com o jogo na frente)
            sb.AppendLine();
            sb.AppendLine("Custo da leitura real (joyGetPosEx), 300 leituras por dispositivo:");
            for (int dv = 0; dv < JoyInput.MaxDevices; dv++)
            {
                uint bt; int pv;
                bool ok = JoyInput.Read(dv, out bt, out pv);
                Stopwatch sw = Stopwatch.StartNew();
                int n = ok ? 300 : 20;
                for (int k = 0; k < n; k++) JoyInput.Read(dv, out bt, out pv);
                double us = sw.Elapsed.TotalMilliseconds * 1000 / n;
                if (ok || dv < 2) sb.AppendLine("  Joy" + (dv + 1) + ": " + (ok ? "ligado" : "não existe") + ", " + us.ToString("0.0", CultureInfo.InvariantCulture) + " µs por leitura" +
                                                (ok ? " = " + (us / 10000 * 100).ToString("0.000", CultureInfo.InvariantCulture) + "% de um núcleo a 100 leituras/s" : " (repetida só a cada 2 s)"));
            }

            sb.Insert(0, (bad == 0 ? "páginas: todos os casos certos" : "páginas: " + bad + " ERRO(S)") + "\r\n");
            File.WriteAllText(Path.Combine(dir, "paginas.txt"), sb.ToString(), new UTF8Encoding(true));
        }

        /// <summary>
        /// --combustivel-teste pasta (v3.6): pilotagem simulada (volta de 4000 m em 100 s, 2,5 L por volta). Confere a
        /// estimativa já na volta de saída do box, a volta vista pela metade fora da média e o consumo lembrado.
        /// </summary>
        static void FuelTest(string dir)
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder(); int bad = 0;
            Action<string, bool> check = (what, ok) => { sb.AppendLine((ok ? "OK    " : "ERRO: ") + what); if (!ok) bad++; };
            const float LEN = 4000, LAPT = 100, PER = 2.5f;
            SharedMemory d = SharedMemory.CreateEmpty();
            d.mTrackLength = LEN; d.mNumParticipants = 1; d.mViewedParticipantIndex = 0; d.mGameState = SM.GAME_INGAME_PLAYING;
            d.mSessionState = SM.SESSION_PRACTICE; d.mFuelCapacity = 100; d.mParticipantInfo[0].mIsActive = true;
            double[] st = { 0, 60 }; // posição em voltas, litros
            Action<Tracker, double, double> drive = (tr, to, pitUntil) =>
            {
                double dx = 1.0 / (LAPT * 30);
                while (st[0] < to - 1e-9)
                {
                    int lapBefore = (int)Math.Floor(st[0]);
                    st[0] += dx; st[1] -= PER * dx;
                    int lap = (int)Math.Floor(st[0]);
                    double pos = st[0] - lap;
                    if (lap != lapBefore) d.mLastLapTime = LAPT;
                    d.mParticipantInfo[0].mCurrentLapDistance = (float)(pos * LEN);
                    d.mParticipantInfo[0].mLapsCompleted = (uint)lap;
                    d.mCurrentTime = (float)(pos * LAPT);
                    d.mFuelLevel = (float)(st[1] / 100);
                    d.mPitMode = st[0] < pitUntil ? SM.PIT_DRIVING_OUT : SM.PIT_NONE;
                    tr.Update(d, 1 / 30.0, true);
                }
            };
            Tracker.FuelSource src; float v;
            string saved = Path.Combine(dir, "melhores-voltas");
            FuelPainter fp = new FuelPainter();
            Config cfg = new Config(Path.Combine(dir, "nao-existe.ini"));
            Action<Tracker, string> shot = (tr, name) =>
            {
                Ctx c = new Ctx { Cfg = cfg, T = tr, D = d, Connected = true, Locked = true };
                fp.Tick(c);
                using (Bitmap b = OverlayWindow.Draw(fp, c, 1f)) b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
            };

            // A. sai do box (faixa até 10% da volta): antes a 1ª estimativa só vinha no fim da 2ª volta
            Tracker a = new Tracker(saved);
            drive(a, 0.15, 0.10);
            v = a.FuelEstimate(out src);
            check("volta de saída a 15% (5% fora do box): ainda sem estimativa (" + src + ")", src == Tracker.FuelSource.Nenhum);
            shot(a, "1_saida_15");
            drive(a, 0.35, 0.10);
            v = a.FuelEstimate(out src);
            check("volta de saída a 35%: estimativa " + v.ToString("0.00", CultureInfo.InvariantCulture) + " L (" + src + ")", src == Tracker.FuelSource.Parcial && Math.Abs(v - PER) < 0.08f);
            shot(a, "2_saida_35");
            drive(a, 1.30, 0.10);
            v = a.FuelEstimate(out src);
            check("2ª volta a 30% (volta de saída não entra na média): " + v.ToString("0.00", CultureInfo.InvariantCulture) + " L (" + src + ")", src == Tracker.FuelSource.Parcial && a.FuelPerLap.Count == 0);
            drive(a, 2.05, 0.10);
            v = a.FuelEstimate(out src);
            check("fim da 2ª volta: medido " + v.ToString("0.00", CultureInfo.InvariantCulture) + " L (" + src + ")", src == Tracker.FuelSource.Medido && Math.Abs(v - PER) < 0.05f);
            shot(a, "3_medido");

            // B. overlay aberto no meio da volta: a meia volta não pode entrar como volta inteira
            st[0] = 10.5; st[1] = 40;
            Tracker b2 = new Tracker(null);
            drive(b2, 11.02, -1);
            check("aberto no meio da volta: a meia volta ficou fora da média (" + b2.FuelPerLap.Count + " voltas)", b2.FuelPerLap.Count == 0);
            drive(b2, 12.02, -1);
            v = b2.FuelEstimate(out src);
            check("volta seguinte inteira: " + v.ToString("0.00", CultureInfo.InvariantCulture) + " L (" + src + ")", src == Tracker.FuelSource.Medido && Math.Abs(v - PER) < 0.05f);

            // C. sessão nova, mesma pista e carro: o consumo vem lembrado desde o começo
            st[0] = 0; st[1] = 60;
            Tracker c3 = new Tracker(saved);
            drive(c3, 0.05, 0.10);
            v = c3.FuelEstimate(out src);
            check("sessão nova, no box: consumo anterior " + v.ToString("0.00", CultureInfo.InvariantCulture) + " L (" + src + ")", src == Tracker.FuelSource.Anterior && Math.Abs(v - PER) < 0.05f);
            check("arquivo consumo.txt gravado", File.Exists(Path.Combine(saved, "consumo.txt")));
            shot(c3, "4_anterior");
            drive(c3, 0.35, 0.10);
            c3.FuelEstimate(out src);
            check("a medição da volta passa na frente do consumo anterior (" + src + ")", src == Tracker.FuelSource.Parcial);

            sb.Insert(0, (bad == 0 ? "combustível: todos os casos certos" : "combustível: " + bad + " ERRO(S)") + "\r\n");
            File.WriteAllText(Path.Combine(dir, "combustivel.txt"), sb.ToString(), new UTF8Encoding(true));
        }

        /// <summary>
        /// --correndo-teste pasta (v3.5): na Classificação TV, carro na garagem (pela memória do jogo) e carro que abandonou
        /// ficam com a linha vazia; os outros mostram os tempos; a altura não muda (linhas alinhadas com a lista do jogo).
        /// </summary>
        static void RunningTest(string dir)
        {
            Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder(); int bad = 0;
            Action<string, bool> check = (what, ok) => { sb.AppendLine((ok ? "OK    " : "ERRO: ") + what); if (!ok) bad++; };
            string ini = Path.Combine(dir, "overlay.ini");
            File.WriteAllText(ini, "[tv_torre]\r\nestilo=jogo\r\ncolunas=ambas\r\naltura_linha=26\r\nacompanhar_jogo=1\r\n", new UTF8Encoding(false));
            Config cfg = new Config(ini);
            DemoSource demo = new DemoSource(); Tracker tr = new Tracker(null); BroadcastState bs = new BroadcastState(dir);
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0;
            for (int k = 0; k < 30 * 200; k++) { c.D = demo.Step(dt); t += dt; c.Time = t; tr.Update(c.D, dt, true); }
            TvTowerPainter p = new TvTowerPainter();
            Func<Bitmap, List<int>> bands = b =>
            {
                // faixas de linhas com texto (pixel claro e opaco): uma por carro com tempo
                List<int> r = new List<int>(); bool inB = false;
                for (int y = 0; y < b.Height; y++)
                {
                    bool any = false;
                    for (int x = 0; x < b.Width && !any; x++) { Color px = b.GetPixel(x, y); any = px.A > 150 && Math.Max(px.R, Math.Max(px.G, px.B)) > 110; }
                    if (any && !inB) r.Add(y);
                    inB = any;
                }
                return r;
            };
            c.B = bs.Update(c.D, tr, cfg, t, true); p.Tick(c);
            int n = c.B.Lista.Count, h0, rows0;
            using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) { b.Save(Path.Combine(dir, "antes.png"), ImageFormat.Png); h0 = b.Height; rows0 = bands(b).Count; }
            check("antes: " + rows0 + " linhas com tempo de " + n + " carros", rows0 == n && n >= 5);
            int garage = c.B.Lista[3].I, retired = c.B.Lista[4].I;
            c.D.mPitModes[garage] = SM.PIT_IN_GARAGE; c.D.mRaceStates[retired] = SM.RACESTATE_RETIRED;
            int boxCar = c.B.Lista[2].I; c.D.mPitModes[boxCar] = SM.PIT_IN_PIT; // parada no box: continua correndo
            c.B = bs.Update(c.D, tr, cfg, t + 0.1, true); p.Tick(c);
            BCar cg = c.B.Lista.Find(x => x.I == garage), cr = c.B.Lista.Find(x => x.I == retired), cb = c.B.Lista.Find(x => x.I == boxCar);
            check("garagem lida da memória: não está correndo", cg != null && cg.Garagem && !cg.Correndo);
            check("abandono: não está correndo", cr != null && cr.Fora && !cr.Correndo);
            check("parada no box: continua correndo", cb != null && cb.Correndo);
            using (Bitmap b = OverlayWindow.Draw(p, c, 1f))
            {
                b.Save(Path.Combine(dir, "depois.png"), ImageFormat.Png);
                int rows1 = bands(b).Count;
                check("depois: " + rows1 + " linhas com tempo (esperado " + (n - 2) + ")", rows1 == n - 2);
                check("altura igual (" + h0 + " -> " + b.Height + " px): continua alinhado com a lista do jogo", b.Height == h0);
            }
            sb.Insert(0, (bad == 0 ? "correndo: todos os casos certos" : "correndo: " + bad + " ERRO(S)") + "\r\n");
            File.WriteAllText(Path.Combine(dir, "correndo.txt"), sb.ToString(), new UTF8Encoding(true));
        }

        /// <summary>--texto-teste: gráficos de TV em escalas fracionárias, com cada modo de texto, para comparar a nitidez.</summary>
        static void TextTest(string dir, string only, string iniCopy = null)
        {
            Directory.CreateDirectory(dir);
            // 4º argumento opcional: um overlay.ini (cópia) para desenhar com as opções do autor
            Config cfg = new Config(iniCopy != null ? iniCopy : Path.Combine(dir, "nao-existe.ini"));
            DemoSource demo = new DemoSource();
            Tracker tr = new Tracker(null);
            BroadcastState bs = new BroadcastState(dir);
            List<Painter> ps = AllPainters();
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0;
            for (int k = 0; k < 30 * 200; k++)
            {
                c.D = demo.Step(dt); t += dt; c.Time = t;
                tr.Update(c.D, dt, true);
                if (k % 3 == 0) c.B = bs.Update(c.D, tr, cfg, t, true);
                foreach (Painter p in ps) p.Tick(c);
            }
            // quadro "TEMPOS" como no print do autor: treino em Tarumã, monomarca Ginetta
            bs.ShowResults = true; c.B = bs.Update(c.D, tr, cfg, t, true);
            c.B.Corrida = false; c.B.Tipo = "TREINO"; c.B.Pista = "Tarumã Internacional"; c.B.Titulo = "Minha Liga";
            foreach (BCar bc in c.B.Lista) bc.Carro = "Ginetta G55 GT4 Supercup";
            string[] keys = { "tv_sessao", "tv_piloto", "tv_torre", "relativo" };
            if (only != null) keys = only.Split(',');
            TextRenderingHint[] hints = { TextRenderingHint.AntiAliasGridFit, TextRenderingHint.AntiAlias };
            foreach (float sc in new[] { 1f, 1.133f, 1.333f })
                foreach (TextRenderingHint hint in hints)
                    foreach (bool cache in new[] { true, false })
                    {
                        Theme.Hint = hint; Theme.UseCache = cache; Theme.ClearCache();
                        foreach (Painter p in ps)
                        {
                            if (Array.IndexOf(keys, p.Key) < 0) continue;
                            for (int rep = 0; rep < 3; rep++) // o cache só guarda o que aparece de novo
                                using (Bitmap b = OverlayWindow.Draw(p, c, sc))
                                {
                                    if (rep < 2) continue;
                                    if (hint == TextRenderingHint.AntiAlias && cache) b.Save(Path.Combine(dir, string.Format(CultureInfo.InvariantCulture, "{0}_{1:0.000}_transparente.png", p.Key, sc)), ImageFormat.Png);
                                    using (Bitmap o = new Bitmap(b.Width, b.Height))
                                    using (Graphics g = Graphics.FromImage(o))
                                    {
                                        g.Clear(Color.FromArgb(70, 80, 92));
                                        g.DrawImage(b, 0, 0, b.Width, b.Height);
                                        o.Save(Path.Combine(dir, string.Format(CultureInfo.InvariantCulture, "{0}_{1:0.000}_{2}_{3}.png", p.Key, sc,
                                            hint == TextRenderingHint.AntiAlias ? "aa" : "gridfit", cache ? "cache" : "direto")), ImageFormat.Png);
                                    }
                                }
                        }
                    }
            Theme.Hint = TextRenderingHint.AntiAlias; Theme.UseCache = true; Theme.ClearCache();
        }

        /// <summary>
        /// --auditoria-teste: desenha todos os widgets em 4 escalas (1, 1,133, 1,333 e 2), na corrida e num treino com nomes
        /// longos, e confere cada texto: cortado, letra por letra (texto numa fonte de números) ou fora do widget.
        /// Gera auditoria.txt e uma folha de imagens por cenário e escala.
        /// </summary>
        static void AuditTest(string dir)
        {
            Directory.CreateDirectory(dir);
            Config cfg = new Config(Path.Combine(dir, "nao-existe.ini"));
            DemoSource demo = new DemoSource();
            Tracker tr = new Tracker(null);
            BroadcastState bs = new BroadcastState(dir);
            List<Painter> ps = AllPainters();
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0;
            for (int k = 0; k < 30 * 617; k++)
            {
                c.D = demo.Step(dt); t += dt; c.Time = t;
                tr.Update(c.D, dt, true);
                if (k % 3 == 0) c.B = bs.Update(c.D, tr, cfg, t, true);
                foreach (Painter p in ps) p.Tick(c);
                if (k == 30 * 25) // mapa ainda aprendendo a pista (25 s): nada pode sair do quadro
                    foreach (Painter p in ps)
                        if (p is TvMapPainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "mapa_aprendendo.png"), ImageFormat.Png);
            }
            List<string> all = new List<string>();
            int problems = 0;
            foreach (string cen in new[] { "corrida", "treino-longo", "esticado", "so-ultima" })
            {
                bs.ShowResults = cen != "esticado";
                if (cen == "so-ultima") cfg.Set("tv_torre", "colunas", "ultima"); // Classificação da TV só com a última volta (v2.12)
                if (cen == "esticado") // largura e altura próprias no máximo usado na prática
                {
                    foreach (string k in new[] { "pedais", "relativo", "classificacao", "tv_torre" }) cfg.Set(k, "largura", 200);
                    cfg.Set("pedais", "altura", 150);
                }
                c.B = bs.Update(c.D, tr, cfg, t, true);
                if (cen == "treino-longo")
                {
                    c.B.Corrida = false; c.B.Tipo = "TREINO"; c.B.Pista = "Tarumã Internacional"; c.B.Titulo = "Minha Liga";
                    for (int k = 0; k < c.B.Lista.Count; k++)
                    {
                        BCar bc = c.B.Lista[k];
                        bc.Carro = "Ginetta G55 GT4 Supercup";
                        if (k == 1) bc.Nome = "Christopher Albuquerque-Fontana";
                    }
                }
                foreach (float sc in new[] { 1f, 1.133f, 1.333f, 2f })
                {
                    Theme.ClearCache();
                    Theme.Audit = new List<string>();
                    List<Bitmap> imgs = new List<Bitmap>();
                    foreach (Painter p in ps)
                    {
                        SizeF s = p.Measure(c);
                        Theme.AuditSize = new SizeF((float)Math.Ceiling(s.Width * sc), (float)Math.Ceiling(s.Height * sc));
                        Theme.AuditWho = p.Key;
                        for (int rep = 0; rep < 2; rep++) // a 2ª passa pelo cache de desenho
                        {
                            Bitmap b = OverlayWindow.Draw(p, c, sc);
                            if (rep == 1) imgs.Add(b); else b.Dispose();
                        }
                    }
                    string tag = cen + " @" + sc.ToString("0.###", CultureInfo.InvariantCulture);
                    all.Add("== " + tag + ": " + Theme.Audit.Count + " problema(s)");
                    foreach (string a in Theme.Audit) all.Add("  " + a);
                    problems += Theme.Audit.Count;
                    // folha com todos os widgets
                    int W = (int)(2600 * Math.Max(1, sc / 1.333f)), x = 10, y = 10, rowH = 0;
                    List<Point> pos = new List<Point>();
                    foreach (Bitmap b in imgs)
                    {
                        if (x + b.Width > W - 10) { x = 10; y += rowH + 10; rowH = 0; }
                        pos.Add(new Point(x, y)); x += b.Width + 10; rowH = Math.Max(rowH, b.Height);
                    }
                    using (Bitmap sheet = new Bitmap(W, y + rowH + 10))
                    using (Graphics g = Graphics.FromImage(sheet))
                    {
                        g.Clear(Color.FromArgb(70, 80, 92));
                        for (int i = 0; i < imgs.Count; i++) g.DrawImage(imgs[i], pos[i].X, pos[i].Y, imgs[i].Width, imgs[i].Height);
                        sheet.Save(Path.Combine(dir, "folha_" + cen + "_" + sc.ToString("0.000", CultureInfo.InvariantCulture) + ".png"), ImageFormat.Png);
                    }
                    foreach (Bitmap b in imgs) b.Dispose();
                }
            }
            Theme.Audit = null; Theme.AuditWho = null; Theme.ClearCache();
            // aviso de volta inválida (v2.6): aparece logo depois de invalidar e some depois de 5 s
            {
                DemoSource dm = new DemoSource(); Tracker tk = new Tracker(null);
                Ctx cx = new Ctx { Cfg = cfg, T = tk, Demo = true, Connected = true, Locked = true };
                PenaltyPainter pp = new PenaltyPainter();
                double tt = 0, t0 = -1; bool at2 = false, at7 = true;
                for (int s = 0; s < 30 * 1200 && (t0 < 0 || tt < t0 + 7.2); s++)
                {
                    cx.D = dm.Step(dt); tt += dt; cx.Time = tt;
                    tk.Update(cx.D, dt, true);
                    if (t0 < 0 && cx.D.mLapInvalidated) t0 = tt;
                    if (t0 >= 0 && Math.Abs(tt - (t0 + 2)) < dt / 2) at2 = pp.HasContent(cx);
                    if (t0 >= 0 && Math.Abs(tt - (t0 + 7)) < dt / 2) at7 = pp.HasContent(cx);
                }
                bool okInv = t0 >= 0 && at2 && !at7;
                all.Add("aviso de volta inválida: aos 2 s " + (at2 ? "aparece" : "NÃO aparece") + ", aos 7 s " + (at7 ? "AINDA aparece" : "sumiu") + (okInv ? "  OK" : "  ERRO"));
                if (!okInv) problems++;
            }            // batalha por pista (v2.8): o valor da pista vale; sem ele, o geral
            {
                BModel b0 = bs.Update(c.D, tr, cfg, t, true);
                float geral = b0.BatalhaLimite;
                cfg.Set("batalha_pistas", bs.TrackKey, 2.5f);
                float pista = bs.Update(c.D, tr, cfg, t, true).BatalhaLimite;
                bool okB = bs.TrackKey.Length > 0 && Math.Abs(pista - 2.5f) < 0.001f && Math.Abs(geral - 1f) < 0.001f;
                all.Add("batalha por pista (" + bs.TrackKey + "): geral " + geral.ToString("0.0", CultureInfo.InvariantCulture) + " s, com a pista " + pista.ToString("0.0", CultureInfo.InvariantCulture) + " s" + (okB ? "  OK" : "  ERRO"));
                if (!okB) problems++;
            }            all.Insert(0, "auditoria visual: " + problems + " problema(s) no total");
            File.WriteAllLines(Path.Combine(dir, "auditoria.txt"), all.ToArray(), new UTF8Encoding(false));
        }

        /// <summary>
        /// --transferencia-teste pasta (v3.4): importação da pasta anterior e Exportar/Importar (.ams2cfg), tudo em pastas
        /// de teste (o registro do Windows não é tocado: a pasta anterior é passada direto).
        /// </summary>
        static void TransferTest(string dir)
        {
            StringBuilder sb = new StringBuilder();
            int bad = 0;
            Action<string, bool> check = (what, ok) => { sb.AppendLine((ok ? "OK    " : "ERRO: ") + what); if (!ok) bad++; };
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            string old = Path.Combine(dir, "versao-antiga"), neu = Path.Combine(dir, "versao-nova"), pc2 = Path.Combine(dir, "outro-pc");
            Func<string, string, string> W = (p, t) => { Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, t, new UTF8Encoding(false)); return p; };
            Func<string, string> R = p => File.Exists(p) ? File.ReadAllText(p, Encoding.UTF8) : null;
            W(Path.Combine(old, "overlay.ini"), "[geral]\r\nescala=1.2\r\n[relativo]\r\nx=123\r\ny=45\r\n[licenca]\r\ntoken=AMS2-TESTE-ANTIGO\r\n[atalhos]\r\ntravar=Ctrl+9\r\n");
            W(Path.Combine(old, @"mapas\PistaA.txt"), "mapa antigo A");
            W(Path.Combine(old, @"mapas\PistaB.txt"), "mapa antigo B");
            W(Path.Combine(old, @"melhores-voltas\PistaA_Carro.csv"), "voltas");
            W(Path.Combine(old, @"transmissao\pilotos.csv"), "nome;apelido");
            W(Path.Combine(neu, @"mapas\PistaA.txt"), "mapa do pacote A"); // veio no zip novo: não pode ser trocado

            // 1. pasta nova sem overlay.ini
            string from = ConfigTransfer.ImportFromPrevious(neu, old);
            check("importou da pasta anterior: " + from, from != null);
            check("overlay.ini igual ao da pasta anterior (posições, escala, atalhos)", R(Path.Combine(neu, "overlay.ini")) == R(Path.Combine(old, "overlay.ini")));
            check("mapa que já existia na pasta nova ficou como estava", R(Path.Combine(neu, @"mapas\PistaA.txt")) == "mapa do pacote A");
            check("mapa que faltava entrou", R(Path.Combine(neu, @"mapas\PistaB.txt")) == "mapa antigo B");
            check("melhores voltas entraram", R(Path.Combine(neu, @"melhores-voltas\PistaA_Carro.csv")) == "voltas");
            check("pilotos.csv entrou", R(Path.Combine(neu, @"transmissao\pilotos.csv")) == "nome;apelido");
            check("pasta antiga intacta", R(Path.Combine(old, @"mapas\PistaA.txt")) == "mapa antigo A" && File.Exists(Path.Combine(old, "overlay.ini")));
            // 2. não repete nem importa de si mesma
            check("com overlay.ini, não importa de novo", ConfigTransfer.ImportFromPrevious(neu, old) == null);
            Directory.CreateDirectory(pc2);
            check("pasta anotada igual à atual: não importa", ConfigTransfer.ImportFromPrevious(pc2, pc2 + "\\") == null);
            check("pasta anotada que não existe mais: não importa", ConfigTransfer.ImportFromPrevious(pc2, Path.Combine(dir, "apagada")) == null && !File.Exists(Path.Combine(pc2, "overlay.ini")));

            // 2b. achar a pasta anterior sem o registro (vindo da 3.3): vizinhas, com ou sem a subpasta AMS2Overlay
            string viz = Path.Combine(dir, "vizinhas");
            string velha = Path.Combine(viz, "AMS2Overlay"), maisVelha = Path.Combine(viz, @"Overlay-antigo\AMS2Overlay"), semExe = Path.Combine(viz, "so-ini");
            string nova = Path.Combine(viz, @"AMS2Overlay-3.4\AMS2Overlay");
            W(Path.Combine(velha, "overlay.ini"), "[relativo]\r\nx=10\r\n"); W(Path.Combine(velha, "AMS2Overlay.exe"), "x");
            W(Path.Combine(maisVelha, "overlay.ini"), "[relativo]\r\nx=20\r\n"); W(Path.Combine(maisVelha, "AMS2Overlay.exe"), "x");
            W(Path.Combine(semExe, "overlay.ini"), "[relativo]\r\nx=30\r\n");
            File.SetLastWriteTimeUtc(Path.Combine(maisVelha, "overlay.ini"), DateTime.UtcNow.AddDays(-30));
            File.SetLastWriteTimeUtc(Path.Combine(semExe, "overlay.ini"), DateTime.UtcNow.AddDays(1));
            Directory.CreateDirectory(nova);
            string achou = ConfigTransfer.FindPrevious(nova, null, null, null);
            check("sem registro, acha a vizinha mais recente com exe e ini: " + achou, achou != null && string.Equals(achou, Path.GetFullPath(velha), StringComparison.OrdinalIgnoreCase));
            check("pasta anotada no registro tem prioridade", string.Equals(ConfigTransfer.FindPrevious(nova, maisVelha, null, null), Path.GetFullPath(maisVelha), StringComparison.OrdinalIgnoreCase));
            check("pasta do Iniciar com o Windows entra na busca", ConfigTransfer.FindPrevious(Path.Combine(dir, @"isolada\a\b"), null, Path.Combine(maisVelha, "AMS2Overlay.exe"), null) != null);
            check("nada parecido por perto: não acha", ConfigTransfer.FindPrevious(Path.Combine(dir, @"isolada\a\b"), null, null, null) == null);

            // 3. exportar
            string file = Path.Combine(dir, "teste.ams2cfg");
            Config c = new Config(Path.Combine(neu, "overlay.ini"));
            int n = ConfigTransfer.Export(neu, c, file);
            List<string> names = new List<string>(); string iniOut = "";
            using (System.IO.Compression.ZipArchive z = System.IO.Compression.ZipFile.OpenRead(file))
                foreach (System.IO.Compression.ZipArchiveEntry e in z.Entries)
                {
                    names.Add(e.FullName);
                    if (e.FullName == "overlay.ini") using (StreamReader rd = new StreamReader(e.Open(), Encoding.UTF8)) iniOut = rd.ReadToEnd();
                }
            check("exportou " + n + " arquivos: " + string.Join(", ", names.ToArray()), names.Contains("overlay.ini") && names.Contains("mapas/PistaB.txt") && names.Contains("melhores-voltas/PistaA_Carro.csv") && names.Contains("transmissao/pilotos.csv"));
            check("caminhos com /", names.TrueForAll(x => x.IndexOf('\\') < 0));
            check("o arquivo exportado não leva a seção antiga [licenca]", iniOut.IndexOf("licenca", StringComparison.OrdinalIgnoreCase) < 0 && iniOut.IndexOf("AMS2-TESTE", StringComparison.Ordinal) < 0);
            check("o arquivo exportado leva posições e atalhos", iniOut.Contains("x=123") && iniOut.Contains("travar=Ctrl+9"));

            // 4. importar noutro PC (outro token, outras posições)
            W(Path.Combine(pc2, "overlay.ini"), "[relativo]\r\nx=1\r\n[licenca]\r\ntoken=AMS2-TESTE-DESTE-PC\r\n");
            W(Path.Combine(pc2, @"mapas\PistaA.txt"), "mapa deste PC");
            Config c2 = new Config(Path.Combine(pc2, "overlay.ini"));
            ConfigTransfer.ImportResult r = ConfigTransfer.Import(pc2, c2, file);
            Config after = new Config(Path.Combine(pc2, "overlay.ini"));
            check("importou: " + (r.Ok ? "ok" : r.Error), r.Ok);
            check("posições e atalhos vieram do arquivo", after.Get("relativo", "x", "") == "123" && after.Get("atalhos", "travar", "") == "Ctrl+9");
            check("cópia das configurações anteriores em overlay.ini.antes-importar", (R(r.Backup) ?? "").Contains("x=1"));
            check("mapa deste PC não foi trocado", R(Path.Combine(pc2, @"mapas\PistaA.txt")) == "mapa deste PC");
            check("mapa que faltava entrou (" + r.NewFiles + " novos)", R(Path.Combine(pc2, @"mapas\PistaB.txt")) == "mapa antigo B" && r.NewFiles == 3);

            // 5. arquivo malfeito: nada sai da pasta, arquivo sem overlay.ini é recusado
            string evil = Path.Combine(dir, "malfeito.ams2cfg");
            using (System.IO.Compression.ZipArchive z = System.IO.Compression.ZipFile.Open(evil, System.IO.Compression.ZipArchiveMode.Create))
            {
                foreach (string en in new[] { "overlay.ini", "../fora.txt", "mapas/../../fora2.txt", "AMS2Overlay.exe", "mapas/sub/x.txt" })
                    using (StreamWriter w = new StreamWriter(z.CreateEntry(en).Open())) w.Write(en == "overlay.ini" ? "[relativo]\r\nx=7\r\n" : "x");
            }
            r = ConfigTransfer.Import(pc2, new Config(Path.Combine(pc2, "overlay.ini")), evil);
            check("arquivo malfeito: nada fora da pasta nem exe trocado (" + r.NewFiles + " novos)", r.Ok && r.NewFiles == 0 && !File.Exists(Path.Combine(dir, "fora.txt")) && !File.Exists(Path.Combine(pc2, "AMS2Overlay.exe")) && !Directory.Exists(Path.Combine(pc2, @"mapas\sub")));
            string noIni = Path.Combine(dir, "sem-ini.ams2cfg");
            using (System.IO.Compression.ZipArchive z = System.IO.Compression.ZipFile.Open(noIni, System.IO.Compression.ZipArchiveMode.Create)) z.CreateEntry("mapas/x.txt");
            r = ConfigTransfer.Import(pc2, new Config(Path.Combine(pc2, "overlay.ini")), noIni);
            check("arquivo sem overlay.ini recusado: " + r.Error, !r.Ok);

            sb.Insert(0, (bad == 0 ? "transferência: todos os casos certos" : "transferência: " + bad + " ERRO(S)") + "\r\n");
            File.WriteAllText(Path.Combine(dir, "transferencia.txt"), sb.ToString(), new UTF8Encoding(true));
        }

        static void Snapshot(string dir)
        {
            Directory.CreateDirectory(dir);
            Config cfg = new Config(Path.Combine(dir, "nao-existe.ini"));
            DemoSource demo = new DemoSource();
            Tracker tr = new Tracker(null);
            BroadcastState bs = new BroadcastState(dir);
            List<Painter> ps = AllPainters();
            Ctx c = new Ctx { Cfg = cfg, T = tr, Demo = true, Connected = true, Locked = true };
            double dt = 1 / 30.0, t = 0;
            for (int k = 0; k < 30 * 617; k++) // 617 s: chuva já começou e há bandeira amarela no ciclo
            {
                c.D = demo.Step(dt);
                t += dt; c.Time = t;
                tr.Update(c.D, dt, true);
                if (k % 3 == 0) c.B = bs.Update(c.D, tr, cfg, t, true);
                foreach (Painter p in ps) p.Tick(c);
            }
            int W = 2560, H = 1440;
            foreach (string group in new[] { "piloto", "transmissao" })
                using (Bitmap all = new Bitmap(W, H))
                using (Graphics g = Graphics.FromImage(all))
                {
                    using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(120, 150, 175), Color.FromArgb(60, 62, 66), 90f))
                        g.FillRectangle(br, 0, 0, W, H);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(70, 72, 76)), 0, H * 0.55f, W, H * 0.45f);
                    foreach (Painter p in ps)
                    {
                        if (p.Group != group) continue;
                        using (Bitmap b = OverlayWindow.Draw(p, c, 1f))
                        {
                            b.Save(Path.Combine(dir, p.Key + ".png"), ImageFormat.Png);
                            if (p.HasContent(c)) g.DrawImage(b, (int)(W * p.DefX), (int)(H * p.DefY), b.Width, b.Height);
                        }
                    }
                    all.Save(Path.Combine(dir, group == "piloto" ? "_tela.png" : "_tela_tv.png"), ImageFormat.Png);
                }
            // resultado (Ctrl+Alt+R)
            bs.ShowResults = true;
            c.B = bs.Update(c.D, tr, cfg, t, true);
            foreach (Painter p in ps)
                if (p is TvTowerPainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "tv_resultado.png"), ImageFormat.Png); // torre expandida
            // v5.1: quadro completo com sigla e com nome inteiro, e as flechas de posições ganhas
            cfg.Set("tv_torre", "quadro_completo", true);
            foreach (string modo in new[] { "sigla", "nome" })
            {
                cfg.Set("tv_torre", TvResultPainter.NameKey, modo);
                foreach (Painter p in ps)
                    if (p is TvTowerPainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "tv_quadro_" + modo + ".png"), ImageFormat.Png);
            }
            cfg.Set("tv_torre", "quadro_completo", false); cfg.Set("tv_torre", TvResultPainter.NameKey, "sigla");
            // avisos de exemplo (para conferir o visual dos eventos)
            c.B.Eventos.Add(new BEvent { Id = 9001, Tipo = "volta_rapida", Titulo = "VOLTA MAIS RÁPIDA", Texto = "R. Albuquerque  1:30.100", Idade = 3 });
            c.B.Eventos.Add(new BEvent { Id = 9002, Tipo = "box_saida", Titulo = "SAIU DOS BOXES", Texto = "J. Castellano  ·  27.4 s no pit lane", Idade = 2 });
            c.B.Eventos.Add(new BEvent { Id = 9003, Tipo = "ultrapassagem", Titulo = "ULTRAPASSAGEM  P4", Texto = "C. Brandt passa F. Queiroz", Idade = 1 });
            foreach (Painter p in ps)
                if (p is TvEventsPainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "tv_eventos_exemplo.png"), ImageFormat.Png);
            // v5.8: coluna Pun. da Classificação com as quatro etiquetas, e o widget com a coluna desligada
            {
                PenaltyTracker.Car[] px = new PenaltyTracker.Car[5];
                for (int k = 0; k < 5; k++) px[k] = tr.Pen.Get(c.D.Name(c.B.Lista[k + 1].I));
                px[0].Pending = "DT"; px[1].Warned = true; px[2].Pending = "SG"; px[3].Dsq = true; px[4].Pending = "DT"; // o 5º é o carro do jogador
                foreach (bool on in new[] { true, false })
                {
                    cfg.Set("classificacao", "punicoes", on);
                    foreach (Painter p in ps)
                        if (p is StandingsPainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, on ? "classificacao_punicoes.png" : "classificacao_sem_coluna.png"), ImageFormat.Png);
                }
                cfg.Set("classificacao", "punicoes", true);
                foreach (PenaltyTracker.Car q in px) { q.Pending = ""; q.Warned = q.Dsq = false; }
            }
            // v5.5: alerta de volta melhor (a corrida de exemplo é corrida, onde ele não aparece): dois exemplos montados
            BCar vmCar = c.B.Lista[Math.Min(6, c.B.Lista.Count - 1)];
            c.B.VoltaMelhor = new BImprove { I = vmCar.I, Parcial = "1:03.210", Ganho = "-0.215", VsP1 = "+0.412", VsP1Tipo = "mais", Alvo = "PODE IR PARA P4" };
            foreach (Painter p in ps)
                if (p is TvImprovePainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "tv_volta_melhor_exemplo.png"), ImageFormat.Png);
            c.B.VoltaMelhor = new BImprove { I = vmCar.I, Parcial = "1:02.640", Ganho = "-0.331", VsP1 = "-0.158", VsP1Tipo = "menos", Alvo = "PODE FAZER A POLE", Pole = true };
            foreach (Painter p in ps)
                if (p is TvImprovePainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "tv_volta_melhor_pole.png"), ImageFormat.Png);
            c.B.VoltaMelhor = null;
            c.Locked = false;
            using (Bitmap b = OverlayWindow.Draw(ps[0], c, 1f)) b.Save(Path.Combine(dir, "_relativo_destravado.png"), ImageFormat.Png);
            c.Locked = true;
            // v4.5: Delta na volta de saída do box
            c.T.OutLap = true;
            foreach (Painter p in ps)
                if (p is DeltaPainter) using (Bitmap b = OverlayWindow.Draw(p, c, 1f)) b.Save(Path.Combine(dir, "_delta_saida_box.png"), ImageFormat.Png);
            c.T.OutLap = false;
            // aviso rápido dos atalhos
            ToastPainter tp = new ToastPainter { Text = "Widgets ocultos", Sub = "Ctrl + Alt + O mostra de novo  ·  Ctrl + Alt + M restaura tudo", Color = Theme.Yellow };
            using (Bitmap b = OverlayWindow.Draw(tp, c, 1f)) b.Save(Path.Combine(dir, "_aviso.png"), ImageFormat.Png);
        }
    }
}
