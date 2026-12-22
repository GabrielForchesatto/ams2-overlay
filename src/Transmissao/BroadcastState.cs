using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading;

namespace AMS2Overlay
{
    /// <summary>
    /// Monta o estado da transmissão (~10 vezes por segundo): classificação com gaps, carro em foco (a câmera),
    /// batalha mais próxima, eventos (volta mais rápida, boxes, ultrapassagens, abandonos, bandeiras, bandeirada) e mapa.
    /// </summary>
    public sealed class BroadcastState
    {
        sealed class Ev { public int Id; public double T; public string Tipo, Titulo, Texto; }

        public readonly TrackMap Map;
        readonly PilotBook book;
        /// <summary>Classificação da TV na tela (o atalho do resultado esconde ou mostra). Visível por padrão desde a 2.6.</summary>
        public bool ShowResults = true;
        /// <summary>Pista atual (local e traçado), chave do limite da batalha por pista em [batalha_pistas] (v2.8).</summary>
        public string TrackKey = "", TrackLabel = "";

        /// <summary>Limite da batalha (s): o da pista em [batalha_pistas] ou, sem ele, o geral (transmissao.batalha_segundos).</summary>
        public static float BattleLimit(Config cfg, string trackKey)
        {
            float def = cfg.GetF("transmissao", "batalha_segundos", 1.0f);
            return trackKey.Length > 0 ? cfg.GetF("batalha_pistas", trackKey, def) : def;
        }
        readonly List<Ev> evs = new List<Ev>();
        int nextId = 1;
        string sess;
        float best = -1;
        int bestCar = -1;
        bool primed, finished, started;
        int yellow;
        double lastOvertake = -99;
        readonly uint[] pit = new uint[SM.MAX], pos = new uint[SM.MAX], rstate = new uint[SM.MAX];
        readonly double[] pitIn = new double[SM.MAX];
        readonly string[] who = new string[SM.MAX];
        readonly Dictionary<string, int> stops = new Dictionary<string, int>();
        readonly Dictionary<string, uint> grid = new Dictionary<string, uint>();
        bool gridOpen;
        readonly SectorClock sectors = new SectorClock(); // v5.2: setores do Piloto em foco

        public BroadcastState(string baseDir)
        {
            Map = new TrackMap(Path.Combine(baseDir, "mapas"));
            book = new PilotBook(Path.Combine(Path.Combine(baseDir, "transmissao"), "pilotos.csv"));
        }

        static readonly CultureInfo CI = CultureInfo.InvariantCulture;

        public static string Sigla(string name)
        {
            string[] parts = (name ?? "").Split(new[] { ' ', '.', '_', '-', '|' }, StringSplitOptions.RemoveEmptyEntries);
            string pick = "";
            for (int k = parts.Length - 1; k >= 0 && pick.Length == 0; k--)
            {
                string letters = new string(parts[k].Where(char.IsLetter).ToArray());
                if (letters.Length >= 2) pick = letters;
            }
            if (pick.Length == 0) pick = new string((name ?? "").Where(char.IsLetterOrDigit).ToArray());
            string norm = pick.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char ch in norm) if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            string s = sb.ToString().ToUpperInvariant();
            return s.Length > 3 ? s.Substring(0, 3) : s;
        }

        static string Hex(System.Drawing.Color c) { return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); }

        static double TimeLeft(SharedMemory d)
        {
            float t = d.mEventTimeRemaining;
            if (t < 0) return -1;
            if (d.mSessionDuration > 0 && t > d.mSessionDuration * 60 * 1.5) return t / 1000.0;
            return t;
        }

        static string SessionName(uint s)
        {
            switch (s)
            {
                case SM.SESSION_PRACTICE: return "TREINO";
                case SM.SESSION_TEST: return "TESTE";
                case SM.SESSION_QUALIFY: return "CLASSIFICACAO";
                case SM.SESSION_FORMATION_LAP: return "VOLTA DE APRESENTACAO";
                case SM.SESSION_RACE: return "CORRIDA";
                case SM.SESSION_TIME_ATTACK: return "TIME ATTACK";
                default: return "SESSAO";
            }
        }

        void Add(double now, string tipo, string titulo, string texto)
        {
            evs.Add(new Ev { Id = nextId++, T = now, Tipo = tipo, Titulo = titulo, Texto = texto });
            while (evs.Count > 30) evs.RemoveAt(0);
        }

        public BModel OfflineModel(Config cfg)
        {
            BModel m = new BModel { Conectado = false };
            Style(m, cfg);
            return m;
        }

        void Style(BModel m, Config cfg)
        {
            m.Titulo = cfg.Get("transmissao", "titulo", "Minha Liga");
            m.CorHex = cfg.Get("transmissao", "cor", "#1ca6ff");
            m.BarraBandeira = cfg.GetB("tv_sessao", "mostrar_bandeira", true); m.BarraTitulo = cfg.GetB("tv_sessao", "mostrar_titulo", true);
            m.BarraSessao = cfg.GetB("tv_sessao", "mostrar_sessao", true); m.BarraPista = cfg.GetB("tv_sessao", "mostrar_pista", true);
            try { m.Cor = System.Drawing.ColorTranslator.FromHtml(m.CorHex); } catch { m.Cor = Theme.Accent; }
            m.Resultado = ShowResults;
            m.Siglas = TvResultPainter.Siglas(cfg); m.Posicoes = cfg.GetB("tv_torre", "posicoes", true);
            m.LinhasQuadro = Math.Max(5, Math.Min(24, cfg.GetI("tv_torre", TvResultPainter.RowsKeyName, TvResultPainter.RowsDefault12)));
            m.TorreModo = cfg.Get("transmissao", "torre_gap", "alternar");
            m.BatalhaLimite = cfg.GetF("transmissao", "batalha_segundos", 1.0f);
            m.Map = Map;
            m.MapaVersao = Map.Version;
        }

        /// <summary>Monta o modelo da transmissão (usado pelos widgets de TV na tela e pelas páginas do OBS).</summary>
        public BModel Update(SharedMemory d, Tracker t, Config cfg, double now, bool demo)
        {
            Map.Update(d, now, demo);
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            bool race = d.mSessionState == SM.SESSION_RACE || d.mSessionState == SM.SESSION_FORMATION_LAP;

            // ordem por posição
            List<int> order = new List<int>();
            for (int i = 0; i < n; i++) if (d.mParticipantInfo[i].mIsActive && d.mParticipantInfo[i].mRacePosition > 0) order.Add(i);
            order.Sort((a, b) => d.mParticipantInfo[a].mRacePosition.CompareTo(d.mParticipantInfo[b].mRacePosition));
            int leader = order.Count > 0 ? order[0] : -1;

            // sessão nova: zera eventos e memórias
            string key = t != null ? t.SessionKey : (d.Track() + d.mSessionState);
            if (key != sess)
            {
                sess = key; evs.Clear(); best = -1; bestCar = -1; primed = false; finished = false; started = false; yellow = d.mYellowFlagState;
                stops.Clear(); grid.Clear(); gridOpen = true; ShowResults = true; sectors.Reset();
                for (int i = 0; i < SM.MAX; i++) { pit[i] = 0; pos[i] = 0; rstate[i] = 0; pitIn[i] = 0; who[i] = null; }
            }

            string[] names = new string[SM.MAX];
            foreach (int i in order) names[i] = d.Name(i);

            // grid de largada (posições ganhas)
            if (race && gridOpen && leader >= 0)
            {
                if (d.mParticipantInfo[leader].mLapsCompleted >= 1) gridOpen = false;
                else if (!(d.mRaceState == SM.RACESTATE_RACING && grid.Count > 0))
                    foreach (int i in order) grid[names[i]] = d.mParticipantInfo[i].mRacePosition;
            }

            Detect(d, now, order, names, race, leader);
            // v5.3: setores no relógio da sessão (para com o jogo pausado); o relógio do PC seguia andando
            double clock = t != null ? t.Clock : now;
            sectors.Update(d, clock, order, names);

            // intervalos e gaps
            int count = order.Count;
            double[] gapS = new double[SM.MAX], intS = new double[SM.MAX];
            int[] gapLaps = new int[SM.MAX], intLaps = new int[SM.MAX];
            for (int k = 0; k < count; k++)
            {
                int i = order[k];
                gapS[i] = intS[i] = double.NaN;
                if (k == 0 || t == null) continue;
                if (race)
                {
                    gapS[i] = t.RaceGap(d, i, leader, out gapLaps[i]);
                    intS[i] = t.RaceGap(d, i, order[k - 1], out intLaps[i]);
                    if (gapS[i] < 0) gapS[i] = double.NaN; // ainda sem medição
                    if (intS[i] < 0) intS[i] = double.NaN;
                }
                else
                {
                    float b = d.mFastestLapTimes[i], lb = d.mFastestLapTimes[leader], pb = d.mFastestLapTimes[order[k - 1]];
                    if (b > 0 && lb > 0) gapS[i] = b - lb;
                    if (b > 0 && pb > 0) intS[i] = b - pb;
                }
            }

            float overall = -1;
            foreach (int i in order) { float b = d.mFastestLapTimes[i]; if (b > 0 && (overall < 0 || b < overall)) overall = b; }
            bool multi = order.Select(i => d.CarClass(i)).Distinct().Count() > 1;

            BModel m = new BModel { Conectado = true, Demo = demo, T = now, Foco = d.Player };
            Style(m, cfg);
            m.Setores = sectors.Get(d, d.Player, clock, order, race);
            string tloc, tvar; d.TrackParts(out tloc, out tvar);
            TrackKey = (tloc + " " + tvar).Trim().Replace("=", "-").Replace("[", "(").Replace("]", ")");
            TrackLabel = tloc.Length > 0 ? tloc : TrackKey;
            m.BatalhaLimite = BattleLimit(cfg, TrackKey);

            // sessão
            double tl = TimeLeft(d);
            uint lap = leader >= 0 ? d.mParticipantInfo[leader].mCurrentLap : 0;
            bool timed = d.mSessionDuration > 0 && tl >= 0;
            bool leaderDone = leader >= 0 && d.mRaceStates[leader] == SM.RACESTATE_FINISHED;
            string flag = "";
            if (leaderDone) flag = "quadriculada";
            else if (d.mYellowFlagState == 8) flag = "vermelha";
            else if (d.mYellowFlagState >= 1 && d.mYellowFlagState <= 6) flag = "fcy";
            else if (race || d.mSessionState != SM.SESSION_INVALID)
            {
                flag = "verde";
                for (int k = 0; k < count; k++)
                {
                    uint f = d.mHighestFlagColours[order[k]];
                    if (f == SM.FLAG_YELLOW || f == SM.FLAG_DOUBLE_YELLOW) { flag = "amarela"; break; }
                }
            }
            m.Tipo = SessionName(d.mSessionState); m.Corrida = race; m.Pista = d.TrackName();
            m.Volta = lap; m.Voltas = d.mLapsInEvent; m.Restante = timed ? tl : -1;
            m.Bandeira = flag; m.Finalizada = leaderDone;
            m.Chuva = Math.Max(0, Math.Min(1, d.mRainDensity)); m.Ar = d.mAmbientTemperature; m.Asfalto = d.mTrackTemperature;
            m.Vento = Math.Max(0, d.mWindSpeed) * 3.6f; // o jogo publica em m/s

            // carros
            for (int k = 0; k < count; k++)
            {
                int i = order[k];
                ParticipantInfo p = d.mParticipantInfo[i];
                string nm = names[i];
                PilotBook.Entry e = book.Get(nm);
                BCar c = new BCar { I = i, Pos = p.mRacePosition, Volta = p.mCurrentLap, Completas = p.mLapsCompleted, Setor = p.mCurrentSector + 1 };
                c.Nome = e != null && e.Nome.Length > 0 ? e.Nome : nm;
                c.Sigla = e != null && e.Sigla.Length > 0 ? e.Sigla : Sigla(c.Nome);
                c.Numero = e != null ? e.Numero : "";
                c.Classe = d.CarClass(i); c.Carro = d.CarName(i);
                System.Drawing.Color cc = Theme.ClassColor(multi ? c.Classe : c.Carro);
                if (e != null && e.Cor.Length > 0) try { cc = System.Drawing.ColorTranslator.FromHtml(e.Cor); } catch { }
                c.Cor = cc; c.CorHex = Hex(cc);
                uint rs = d.mRaceStates[i];
                c.Estado = rs == SM.RACESTATE_FINISHED ? "terminou" : (rs == SM.RACESTATE_DNF || rs == SM.RACESTATE_RETIRED ? "abandono" :
                           (rs == SM.RACESTATE_DISQUALIFIED ? "desclassificado" : (d.mPitModes[i] != SM.PIT_NONE ? "box" : "pista")));
                c.Garagem = d.mPitModes[i] == SM.PIT_IN_GARAGE;
                float last = d.mLastLapTimes[i], bestL = d.mFastestLapTimes[i];
                c.Ultima = last > 0 ? Theme.LapTime(last) : "";
                c.UltimaTipo = last > 0 && overall > 0 && Math.Abs(last - overall) < 0.0005f ? "roxo" : (last > 0 && bestL > 0 && Math.Abs(last - bestL) < 0.0005f ? "verde" : "");
                c.Melhor = bestL > 0 ? Theme.LapTime(bestL) : "";
                c.MelhorSessao = i == bestCar && bestL > 0;
                if (k == 0) { c.Gap = race ? "LIDER" : Theme.LapTime(bestL); c.Int = c.Gap; c.IntS = double.NaN; }
                else
                {
                    c.Gap = gapLaps[i] > 0 ? "+" + gapLaps[i] + (gapLaps[i] == 1 ? " VOLTA" : " VOLTAS") : (double.IsNaN(gapS[i]) ? "" : "+" + gapS[i].ToString(race ? "0.0" : "0.000", CI));
                    c.Int = intLaps[i] > 0 ? "+" + intLaps[i] + (intLaps[i] == 1 ? " VOLTA" : " VOLTAS") : (double.IsNaN(intS[i]) ? "" : "+" + intS[i].ToString(race ? "0.0" : "0.000", CI));
                    c.IntS = intLaps[i] > 0 ? double.NaN : intS[i];
                }
                uint g0;
                c.Ganho = race && grid.TryGetValue(nm, out g0) && g0 > 0 ? (int?)((int)g0 - (int)p.mRacePosition) : null;
                int nstops; stops.TryGetValue(nm, out nstops); c.Paradas = nstops;
                c.D = d.mTrackLength > 0 ? p.mCurrentLapDistance / d.mTrackLength : 0;
                float nx = 0, ny = 0;
                c.NoMapa = p.mWorldPosition != null && Map.Norm(p.mWorldPosition[0], p.mWorldPosition[2], out nx, out ny);
                c.X = nx; c.Y = ny;
                PenaltyTracker.Car pc = t != null ? t.Pen.Get(nm) : null;
                if (pc != null)
                {
                    c.Invalidas = pc.Invalid;
                    c.Punicao = pc.Tag;
                }
                m.Lista.Add(c);
            }

            // v5.5: alerta de volta melhor (treino e classificação)
            SectorClock.Improve imp = sectors.Improving(d, order, race);
            if (imp != null)
            {
                Func<float, string> sg = v => (v >= 0 ? "+" : "-") + Math.Abs(Math.Round(v, 3)).ToString("0.000", CI);
                BImprove bi = new BImprove { I = imp.I, Parcial = Theme.LapTime(imp.Partial), Ganho = sg(imp.Gain), Pole = imp.Pole || imp.Leader };
                if (imp.HasP1) { bi.VsP1 = sg(imp.VsP1); bi.VsP1Tipo = imp.VsP1 < -0.0005f ? "menos" : (imp.VsP1 > 0.0005f ? "mais" : ""); }
                int cur = order.IndexOf(imp.I) + 1;
                bi.Alvo = imp.Leader ? "MELHORANDO A POLE" : (imp.Target == 1 ? "PODE FAZER A POLE" :
                          (imp.Target > 0 && imp.Target < cur ? "PODE IR PARA P" + imp.Target : "MELHORANDO O TEMPO"));
                m.VoltaMelhor = bi;
            }

            // batalha: o carro em foco tem prioridade; senão, a disputa mais apertada da pista
            float limit = m.BatalhaLimite;
            int bFront = -1, bBack = -1; double bGap = double.MaxValue;
            int focus = d.Player;
            if (race)
            {
                int fk = order.IndexOf(focus);
                if (fk > 0 && intLaps[focus] == 0 && !double.IsNaN(intS[focus]) && intS[focus] < limit) { bFront = order[fk - 1]; bBack = focus; bGap = intS[focus]; }
                else if (fk >= 0 && fk + 1 < count && intLaps[order[fk + 1]] == 0 && !double.IsNaN(intS[order[fk + 1]]) && intS[order[fk + 1]] < limit)
                { bFront = focus; bBack = order[fk + 1]; bGap = intS[order[fk + 1]]; }
                else
                    for (int k = 1; k < count; k++)
                    {
                        int i = order[k];
                        if (intLaps[i] != 0 || double.IsNaN(intS[i]) || intS[i] >= limit || intS[i] >= bGap) continue;
                        if (d.mPitModes[i] != SM.PIT_NONE || d.mPitModes[order[k - 1]] != SM.PIT_NONE) continue;
                        bFront = order[k - 1]; bBack = i; bGap = intS[i];
                    }
            }
            if (bFront >= 0) { m.BFrente = bFront; m.BTras = bBack; m.BGap = bGap; m.BPos = d.mParticipantInfo[bFront].mRacePosition; }

            // punições (v2.4): pendentes, desclassificados, advertências do último minuto e "cumpriu" dos últimos 30 s
            if (t != null)
                foreach (PenaltyTracker.Item it in t.Pen.Active(t.Clock, 6))
                {
                    PilotBook.Entry pe = book.Get(it.Name);
                    m.Punicoes.Add(new BPen { Nome = pe != null && pe.Nome.Length > 0 ? pe.Nome : it.Name, Tipo = it.Tipo, Texto = it.Texto, Volta = it.Volta, Idade = t.Clock - it.T });
                }

            // eventos recentes (último minuto)
            foreach (Ev ev in evs)
                if (now - ev.T <= 60) m.Eventos.Add(new BEvent { Id = ev.Id, Tipo = ev.Tipo, Titulo = ev.Titulo, Texto = ev.Texto, Idade = now - ev.T });
            return m;
        }

        /// <summary>O mesmo modelo em JSON, para as páginas do OBS (/api/eventos e /api/estado).</summary>
        public static string ToJson(BModel m)
        {
            StringBuilder sb = new StringBuilder(8192);
            sb.Append("{\"conectado\":").Append(J.B(m.Conectado)).Append(",\"demo\":").Append(J.B(m.Demo)).Append(",\"t\":").Append(J.F(m.T, "0.00"));
            sb.Append(",\"estilo\":{\"titulo\":").Append(J.Q(m.Titulo)).Append(",\"cor\":").Append(J.Q(m.CorHex))
              .Append(",\"barra\":{\"bandeira\":").Append(J.B(m.BarraBandeira)).Append(",\"titulo\":").Append(J.B(m.BarraTitulo))
              .Append(",\"sessao\":").Append(J.B(m.BarraSessao)).Append(",\"pista\":").Append(J.B(m.BarraPista)).Append("}}");
            sb.Append(",\"cena\":{\"resultado\":").Append(J.B(m.Resultado)).Append(",\"torreModo\":").Append(J.Q(m.TorreModo))
              .Append(",\"siglas\":").Append(J.B(m.Siglas)).Append(",\"posicoes\":").Append(J.B(m.Posicoes)).Append(",\"linhas\":").Append(m.LinhasQuadro)
              .Append(",\"batalhaLimite\":").Append(J.F(m.BatalhaLimite, "0.0")).Append('}');
            sb.Append(",\"mapaVersao\":").Append(m.MapaVersao);
            if (!m.Conectado) { sb.Append('}'); return sb.ToString(); }
            sb.Append(",\"sessao\":{\"tipo\":").Append(J.Q(m.Tipo)).Append(",\"corrida\":").Append(J.B(m.Corrida))
              .Append(",\"pista\":").Append(J.Q(m.Pista)).Append(",\"volta\":").Append(m.Volta).Append(",\"voltas\":").Append(m.Voltas)
              .Append(",\"restante\":").Append(m.Restante >= 0 ? J.F(m.Restante, "0") : "null")
              .Append(",\"bandeira\":").Append(J.Q(m.Bandeira)).Append(",\"finalizada\":").Append(J.B(m.Finalizada))
              .Append(",\"chuva\":").Append(J.F(m.Chuva, "0.00")).Append(",\"ar\":").Append(J.F(m.Ar, "0")).Append(",\"asfalto\":").Append(J.F(m.Asfalto, "0"))
              .Append(",\"vento\":").Append(J.F(m.Vento, "0"))
              .Append(",\"carros\":").Append(m.Lista.Count).Append('}');
            sb.Append(",\"foco\":").Append(m.Foco);
            if (m.Setores != null)
            {
                sb.Append(",\"setores\":{\"t\":[");
                for (int s = 0; s < 4; s++) sb.Append(s > 0 ? "," : "").Append(J.Q(m.Setores.T[s]));
                sb.Append("],\"c\":[");
                for (int s = 0; s < 4; s++) sb.Append(s > 0 ? "," : "").Append(J.Q(m.Setores.Cor[s]));
                sb.Append("],\"d\":[");
                for (int s = 0; s < 4; s++) sb.Append(s > 0 ? "," : "").Append(J.Q(m.Setores.Dif[s]));
                sb.Append("],\"dc\":[");
                for (int s = 0; s < 4; s++) sb.Append(s > 0 ? "," : "").Append(J.Q(m.Setores.DifTipo[s]));
                sb.Append("],\"agora\":").Append(m.Setores.Atual).Append('}');
            }
            else sb.Append(",\"setores\":null");
            sb.Append(",\"lista\":[");
            for (int k = 0; k < m.Lista.Count; k++)
            {
                BCar c = m.Lista[k];
                if (k > 0) sb.Append(',');
                sb.Append("{\"i\":").Append(c.I).Append(",\"pos\":").Append(c.Pos)
                  .Append(",\"nome\":").Append(J.Q(c.Nome)).Append(",\"sigla\":").Append(J.Q(c.Sigla))
                  .Append(",\"numero\":").Append(J.Q(c.Numero)).Append(",\"cor\":").Append(J.Q(c.CorHex))
                  .Append(",\"classe\":").Append(J.Q(c.Classe)).Append(",\"carro\":").Append(J.Q(c.Carro))
                  .Append(",\"volta\":").Append(c.Volta).Append(",\"completas\":").Append(c.Completas)
                  .Append(",\"gap\":").Append(J.Q(c.Gap)).Append(",\"int\":").Append(J.Q(c.Int))
                  .Append(",\"intS\":").Append(double.IsNaN(c.IntS) ? "null" : J.F(c.IntS, "0.000"))
                  .Append(",\"ultima\":").Append(J.Q(c.Ultima)).Append(",\"ultimaTipo\":").Append(J.Q(c.UltimaTipo))
                  .Append(",\"melhor\":").Append(J.Q(c.Melhor)).Append(",\"melhorSessao\":").Append(J.B(c.MelhorSessao))
                  .Append(",\"estado\":").Append(J.Q(c.Estado)).Append(",\"paradas\":").Append(c.Paradas)
                  .Append(",\"ganho\":").Append(c.Ganho.HasValue ? c.Ganho.Value.ToString(CI) : "null")
                  .Append(",\"setor\":").Append(c.Setor).Append(",\"d\":").Append(J.F(c.D, "0.000"))
                  .Append(",\"pun\":").Append(J.Q(c.Punicao)).Append(",\"inv\":").Append(c.Invalidas)
                  .Append(",\"x\":").Append(c.NoMapa ? J.F(c.X, "0.0000") : "null").Append(",\"y\":").Append(c.NoMapa ? J.F(c.Y, "0.0000") : "null")
                  .Append('}');
            }
            sb.Append(']');
            if (m.BFrente >= 0)
                sb.Append(",\"batalha\":{\"frente\":").Append(m.BFrente).Append(",\"tras\":").Append(m.BTras)
                  .Append(",\"pos\":").Append(m.BPos).Append(",\"gap\":").Append(J.F(m.BGap, "0.000")).Append('}');
            else sb.Append(",\"batalha\":null");
            if (m.VoltaMelhor != null)
            {
                BImprove v = m.VoltaMelhor;
                sb.Append(",\"voltaMelhor\":{\"i\":").Append(v.I).Append(",\"parcial\":").Append(J.Q(v.Parcial)).Append(",\"ganho\":").Append(J.Q(v.Ganho))
                  .Append(",\"vsP1\":").Append(J.Q(v.VsP1)).Append(",\"vsP1Tipo\":").Append(J.Q(v.VsP1Tipo)).Append(",\"alvo\":").Append(J.Q(v.Alvo))
                  .Append(",\"pole\":").Append(J.B(v.Pole)).Append('}');
            }
            else sb.Append(",\"voltaMelhor\":null");
            sb.Append(",\"eventos\":[");
            for (int k = 0; k < m.Eventos.Count; k++)
            {
                BEvent ev = m.Eventos[k];
                if (k > 0) sb.Append(',');
                sb.Append("{\"id\":").Append(ev.Id).Append(",\"tipo\":").Append(J.Q(ev.Tipo)).Append(",\"titulo\":").Append(J.Q(ev.Titulo))
                  .Append(",\"texto\":").Append(J.Q(ev.Texto)).Append(",\"idade\":").Append(J.F(ev.Idade, "0.0")).Append('}');
            }
            sb.Append(']');
            sb.Append(",\"punicoes\":[");
            for (int k = 0; k < m.Punicoes.Count; k++)
            {
                BPen pn = m.Punicoes[k];
                if (k > 0) sb.Append(',');
                sb.Append("{\"nome\":").Append(J.Q(pn.Nome)).Append(",\"tipo\":").Append(J.Q(pn.Tipo)).Append(",\"texto\":").Append(J.Q(pn.Texto))
                  .Append(",\"volta\":").Append(pn.Volta).Append(",\"idade\":").Append(J.F(pn.Idade, "0.0")).Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }
        void Detect(SharedMemory d, double now, List<int> order, string[] names, bool race, int leader)
        {
            // volta mais rápida da sessão
            float overall = -1; int holder = -1;
            foreach (int i in order) { float b = d.mFastestLapTimes[i]; if (b > 0 && (overall < 0 || b < overall)) { overall = b; holder = i; } }
            if (overall > 0 && (best < 0 || overall < best - 0.0005f))
            {
                if (best > 0 && primed) Add(now, "volta_rapida", race ? "VOLTA MAIS RÁPIDA" : "MELHOR TEMPO", names[holder] + "  " + Theme.LapTime(overall));
                best = overall; bestCar = holder;
            }
            else if (overall > 0) bestCar = holder;

            // largada
            if (race && !started && d.mRaceState == SM.RACESTATE_RACING && d.mSessionState == SM.SESSION_RACE)
            {
                started = true;
                if (primed) Add(now, "largada", "LARGADA", d.TrackName());
            }

            // bandeiras gerais (FCY / bandeira vermelha)
            if (d.mYellowFlagState != yellow)
            {
                int y = d.mYellowFlagState;
                if (primed)
                {
                    if (y >= 1 && y <= 6 && (yellow == 0 || yellow > 6)) Add(now, "bandeira", "FULL COURSE YELLOW", "Pista neutralizada");
                    else if (y == 7) Add(now, "bandeira_verde", "RELARGADA", "Bandeira verde");
                    else if (y == 8) Add(now, "bandeira_vermelha", "BANDEIRA VERMELHA", "Corrida interrompida");
                }
                yellow = y;
            }

            foreach (int i in order)
            {
                string nm = names[i];
                if (who[i] != nm) { who[i] = nm; pit[i] = d.mPitModes[i]; pos[i] = d.mParticipantInfo[i].mRacePosition; rstate[i] = d.mRaceStates[i]; pitIn[i] = 0; continue; }

                // boxes (só em corrida)
                uint pm = d.mPitModes[i];
                if (race && primed)
                {
                    if (pit[i] == SM.PIT_NONE && (pm == SM.PIT_DRIVING_INTO || pm == SM.PIT_IN_PIT)) { pitIn[i] = now; Add(now, "box", "BOX", nm + " entra nos boxes"); }
                    else if (pit[i] != SM.PIT_NONE && pm == SM.PIT_NONE && pitIn[i] > 0)
                    {
                        int c; stops.TryGetValue(nm, out c); stops[nm] = c + 1;
                        Add(now, "box_saida", "SAIU DOS BOXES", nm + "  ·  " + (now - pitIn[i]).ToString("0.0", CI) + " s no pit lane");
                        pitIn[i] = 0;
                    }
                }
                pit[i] = pm;

                // abandono / desclassificação / chegada do líder
                uint rs = d.mRaceStates[i];
                if (rs != rstate[i] && primed)
                {
                    if (rs == SM.RACESTATE_DNF || rs == SM.RACESTATE_RETIRED) Add(now, "abandono", "ABANDONO", nm);
                    else if (rs == SM.RACESTATE_DISQUALIFIED) Add(now, "abandono", "DESCLASSIFICADO", nm);
                    else if (rs == SM.RACESTATE_FINISHED && i == leader && race && !finished) { finished = true; Add(now, "bandeirada", "BANDEIRADA", "Vitória de " + nm); }
                }
                rstate[i] = rs;
            }

            // ultrapassagens: troca entre dois carros vizinhos, ambos na pista, depois da primeira volta
            int maxPos = 99;
            bool afterLap1 = leader >= 0 && d.mParticipantInfo[leader].mLapsCompleted >= 1;
            if (race && primed && afterLap1 && now - lastOvertake > 2.5)
            {
                foreach (int i in order)
                {
                    uint np = d.mParticipantInfo[i].mRacePosition;
                    if (pos[i] == 0 || np >= pos[i] || pos[i] - np != 1 || np > maxPos) continue;
                    if (d.mPitModes[i] != SM.PIT_NONE) continue;
                    foreach (int j in order)
                    {
                        if (j == i || pos[j] != np || d.mParticipantInfo[j].mRacePosition != np + 1) continue;
                        if (d.mPitModes[j] != SM.PIT_NONE || d.mRaceStates[j] != SM.RACESTATE_RACING) break;
                        Add(now, "ultrapassagem", "ULTRAPASSAGEM  P" + np, names[i] + " passa " + names[j]);
                        lastOvertake = now;
                        break;
                    }
                    if (lastOvertake == now) break;
                }
            }
            foreach (int i in order) pos[i] = d.mParticipantInfo[i].mRacePosition;
            primed = true;
        }
    }
}
