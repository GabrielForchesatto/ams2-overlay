using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace AMS2Overlay
{
    // Gravador de teste: lê a memória compartilhada do AMS2 enquanto um replay passa no jogo
    // e grava tudo em CSV, para conferir se o jogo publica os dados de todos os carros no replay.
    // Não mostra nada no jogo e não toca no overlay.
    static class Gravador
    {
        static volatile bool parar;

        static string NomeEstado(uint g)
        {
            switch (g)
            {
                case SM.GAME_EXITED: return "jogo fechado";
                case SM.GAME_FRONT_END: return "menu";
                case SM.GAME_INGAME_PLAYING: return "pilotando";
                case SM.GAME_INGAME_PAUSED: return "pausado";
                case SM.GAME_INGAME_INMENU_TIME_TICKING: return "menu na pista";
                case SM.GAME_INGAME_RESTARTING: return "reiniciando";
                case SM.GAME_INGAME_REPLAY: return "REPLAY (na pista)";
                case SM.GAME_FRONT_END_REPLAY: return "REPLAY (do menu)";
                default: return "estado " + g;
            }
        }

        static string F(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        static int Main(string[] args)
        {
            double limite = 0; // --teste N: para sozinho depois de N segundos
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "--teste" && i + 1 < args.Length) limite = double.Parse(args[i + 1], CultureInfo.InvariantCulture);
            int intervaloMs = 100; // 10 gravações por segundo

            string pasta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gravacoes");
            Directory.CreateDirectory(pasta);
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string arqDados = Path.Combine(pasta, "replay_" + stamp + ".csv");
            string arqPilotos = Path.Combine(pasta, "replay_" + stamp + "_pilotos.csv");

            Console.CancelKeyPress += delegate (object s, ConsoleCancelEventArgs e) { e.Cancel = true; parar = true; };
            Console.WriteLine("Gravador de replay do AMS2 (teste)");
            Console.WriteLine("Abra o replay no jogo e deixe passar. Para terminar, aperte Q ou Ctrl+C nesta janela.");
            Console.WriteLine("Gravando em: " + arqDados);
            Console.WriteLine();

            var estados = new Dictionary<string, int>();
            var carrosVistos = new HashSet<string>();
            long linhas = 0, amostras = 0, amostrasComVariosAndando = 0;
            int maxAndando = 0;
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            long ultimaGravacao = -intervaloMs, ultimoStatus = 0, ultimoFlush = 0;
            string rosterAnterior = "";
            var enc = new UTF8Encoding(true);

            using (var r = new SharedMemoryReader())
            using (var w = new StreamWriter(arqDados, false, enc))
            using (var wp = new StreamWriter(arqPilotos, false, enc))
            {
                w.WriteLine("t_ms;jogo;sessao;estado_corrida;foco;tempo_restante;colisao_idx;colisao_forca;batida;idx;pos;voltas;volta_atual;setor;dist_volta;x;y;z;vel_ms;estado_carro;pit;ultima_volta;melhor_volta;bandeira");
                wp.WriteLine("t_ms;idx;nome;carro;classe");

                while (!parar)
                {
                    long agora = relogio.ElapsedMilliseconds;
                    if (limite > 0 && agora > limite * 1000) break;
                    try { while (Console.KeyAvailable) { var k = Console.ReadKey(true); if (k.Key == ConsoleKey.Q) parar = true; } }
                    catch (InvalidOperationException) { }

                    r.Read();
                    var d = r.Data;
                    bool conectado = r.Connected && r.Live;

                    if (conectado && agora - ultimaGravacao >= intervaloMs)
                    {
                        ultimaGravacao = agora;
                        amostras++;
                        string est = NomeEstado(d.mGameState);
                        int c; estados.TryGetValue(est, out c); estados[est] = c + 1;

                        // lista de pilotos: grava de novo sempre que muda
                        var sbR = new StringBuilder();
                        for (int i = 0; i < SM.MAX; i++)
                            if (d.mParticipantInfo[i].mIsActive) sbR.Append(i).Append('|').Append(d.Name(i)).Append('|').Append(d.CarName(i)).Append('\n');
                        string roster = sbR.ToString();
                        if (roster != rosterAnterior)
                        {
                            rosterAnterior = roster;
                            for (int i = 0; i < SM.MAX; i++)
                                if (d.mParticipantInfo[i].mIsActive)
                                {
                                    wp.WriteLine(agora + ";" + i + ";" + d.Name(i).Replace(";", ",") + ";" + d.CarName(i).Replace(";", ",") + ";" + d.CarClass(i).Replace(";", ","));
                                    carrosVistos.Add(d.Name(i));
                                }
                        }

                        string comum = agora + ";" + d.mGameState + ";" + d.mSessionState + ";" + d.mRaceState + ";" + d.mViewedParticipantIndex + ";" +
                            F(d.mEventTimeRemaining) + ";" + d.mLastOpponentCollisionIndex + ";" + F(d.mLastOpponentCollisionMagnitude) + ";" + d.mCrashState + ";";
                        int andando = 0;
                        for (int i = 0; i < SM.MAX; i++)
                        {
                            var p = d.mParticipantInfo[i];
                            if (!p.mIsActive) continue;
                            float vel = d.mSpeeds[i];
                            if (vel > 1f) andando++;
                            w.WriteLine(comum + i + ";" + p.mRacePosition + ";" + p.mLapsCompleted + ";" + p.mCurrentLap + ";" + p.mCurrentSector + ";" +
                                F(p.mCurrentLapDistance) + ";" + F(p.mWorldPosition[0]) + ";" + F(p.mWorldPosition[1]) + ";" + F(p.mWorldPosition[2]) + ";" +
                                F(vel) + ";" + d.mRaceStates[i] + ";" + d.mPitModes[i] + ";" + F(d.mLastLapTimes[i]) + ";" + F(d.mFastestLapTimes[i]) + ";" +
                                d.mHighestFlagColours[i]);
                            linhas++;
                        }
                        if (andando > maxAndando) maxAndando = andando;
                        if (andando >= 2) amostrasComVariosAndando++;

                        if (agora - ultimoStatus >= 1000)
                        {
                            ultimoStatus = agora;
                            string msg = "\r" + est + " | carros: " + carrosVistos.Count + " | andando agora: " + andando + " | linhas: " + linhas + "      ";
                            Console.Write(msg);
                        }
                    }
                    else if (!conectado && agora - ultimoStatus >= 1000)
                    {
                        ultimoStatus = agora;
                        Console.Write("\rEsperando o jogo (memoria compartilhada = Project CARS 2)...                    ");
                    }

                    if (agora - ultimoFlush >= 1000) { ultimoFlush = agora; w.Flush(); wp.Flush(); }
                    Thread.Sleep(15);
                }
            }

            Console.WriteLine();
            Console.WriteLine();
            Console.WriteLine("Resumo");
            Console.WriteLine("  amostras: " + amostras + " | linhas: " + linhas);
            Console.WriteLine("  pilotos vistos: " + carrosVistos.Count);
            Console.WriteLine("  mais carros andando ao mesmo tempo: " + maxAndando + " (amostras com 2 ou mais andando: " + amostrasComVariosAndando + ")");
            foreach (var kv in estados) Console.WriteLine("  " + kv.Key + ": " + kv.Value + " amostras");
            Console.WriteLine("  arquivo: " + arqDados);
            if (limite <= 0)
            {
                Console.WriteLine();
                Console.WriteLine("Pode fechar esta janela.");
                try { Console.ReadKey(true); } catch (InvalidOperationException) { }
            }
            return 0;
        }
    }
}
