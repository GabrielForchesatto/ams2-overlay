using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;

namespace AMS2Overlay
{
    /// <summary>Desenha um widget em coordenadas lógicas (a escala é aplicada pela janela).</summary>
    public abstract class Painter
    {
        public readonly string Key, Title;
        /// <summary>Posição padrão em fração da tela (x, y).</summary>
        public float DefX, DefY;
        public bool DefOn = true;
        /// <summary>Tamanho, largura e altura padrão (v4.3, DefaultLayout).</summary>
        public float DefScale = 1f;
        public int DefWidth = 100, DefHeight = 100;
        /// <summary>"piloto" (widgets de pilotagem) ou "transmissao" (gráficos de TV); só o grupo do modo atual aparece.</summary>
        public string Group = "piloto";
        /// <summary>Taxa máxima de redesenho (0 = a cada quadro).</summary>
        public float Hz;
        protected Painter(string key, string title, float dx, float dy) { Key = key; Title = title; DefX = dx; DefY = dy; }
        public abstract SizeF Measure(Ctx c);
        public abstract void Paint(Graphics g, Ctx c);
        public virtual bool HasContent(Ctx c) { return true; }
        public virtual void Tick(Ctx c) { }

        // ---- largura e altura próprias (v2.4): mais espaço mostra mais conteúdo, sem esticar as letras
        /// <summary>O widget aceita largura própria (chave "largura", em %).</summary>
        public virtual bool CanWiden { get { return false; } }
        /// <summary>O widget aceita altura própria (chave "altura", em %).</summary>
        public virtual bool CanHeighten { get { return false; } }
        /// <summary>Em listas, a altura vira número de linhas: chave da opção de linhas (ou null) e os limites dela.</summary>
        public virtual string RowsKey { get { return null; } }
        public virtual int RowsDefault { get { return 0; } }
        public virtual int RowsMin { get { return 1; } }
        public virtual int RowsMax { get { return 40; } }
        public const int MinStretch = 60, MaxStretch = 400;
        /// <summary>Multiplicador da largura (1 = padrão).</summary>
        public float Wm(Ctx c) { return CanWiden ? Math.Max(MinStretch, Math.Min(MaxStretch, c.Cfg.GetI(Key, "largura", DefWidth))) / 100f : 1f; }
        /// <summary>Multiplicador da altura (1 = padrão).</summary>
        public float Hm(Ctx c) { return CanHeighten ? Math.Max(MinStretch, Math.Min(MaxStretch, c.Cfg.GetI(Key, "altura", DefHeight))) / 100f : 1f; }

        /// <summary>Faixa de título ligada (geral.cabecalhos).</summary>
        protected static bool Heads(Ctx c) { return c.Cfg.GetB("geral", "cabecalhos", true); }
        protected static float HeadH(Ctx c) { return Heads(c) ? Theme.HeadH : 0; }

        /// <summary>Fundo + faixa de título; devolve o y onde começa o conteúdo.</summary>
        protected static float Frame(Graphics g, Ctx c, float w, float h, string title, string right)
        {
            Theme.Panel(g, w, h);
            if (!Heads(c)) return 0;
            Theme.Header(g, w, title, right, Theme.Accent);
            return Theme.HeadH;
        }

        /// <summary>
        /// Melhor setor da pista na sessão (s = 0, 1, 2): o menor entre os melhores setores de todos os carros, ou -1.
        /// v4.3: mFastestSectorXTime é o melhor setor do próprio jogador (por isso o roxo saía no lugar do verde).
        /// </summary>
        protected internal static float TrackBestSector(SharedMemory d, int s)
        {
            float[] arr = s == 0 ? d.mFastestSector1Times : (s == 1 ? d.mFastestSector2Times : d.mFastestSector3Times);
            float best = -1;
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < n; i++)
            {
                if (!d.mParticipantInfo[i].mIsActive) continue;
                float v = arr[i];
                if (v > 0 && (best < 0 || v < best)) best = v;
            }
            return best;
        }

        protected static bool IsRace(SharedMemory d) { return d.mSessionState == SM.SESSION_RACE || d.mSessionState == SM.SESSION_FORMATION_LAP; }

        protected static bool InPit(uint pitMode)
        {
            return pitMode == SM.PIT_DRIVING_INTO || pitMode == SM.PIT_IN_PIT || pitMode == SM.PIT_DRIVING_OUT ||
                   pitMode == SM.PIT_IN_GARAGE || pitMode == SM.PIT_DRIVING_OUT_GARAGE;
        }

        protected static void Tag(Graphics g, string s, Color bg, Color fg, float x, float y, float w, float h) { Theme.Chip(g, s, bg, fg, x, y, w, h); }

        protected static bool MultiClass(SharedMemory d)
        {
            string first = null;
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            for (int i = 0; i < n; i++)
            {
                if (!d.mParticipantInfo[i].mIsActive) continue;
                string c = d.CarClass(i);
                if (first == null) first = c;
                else if (c != first) return true;
            }
            return false;
        }

        protected static double TimeLeft(SharedMemory d)
        {
            float t = d.mEventTimeRemaining;
            if (t < 0) return -1;
            // O cabeçalho diz milissegundos; na prática pode vir em segundos. Decide pela duração da sessão.
            if (d.mSessionDuration > 0 && t > d.mSessionDuration * 60 * 1.5) return t / 1000.0;
            return t;
        }

        /// <summary>"12:34" (tempo restante) ou "V 5/20" (voltas), do ponto de vista do líder.</summary>
        protected static string Progress(SharedMemory d)
        {
            double tl = TimeLeft(d);
            if (d.mSessionDuration > 0 && tl >= 0) return Theme.Clock(tl);
            if (d.mLapsInEvent > 0)
            {
                uint lap = 0;
                int n = Math.Min(d.mNumParticipants, SM.MAX);
                for (int i = 0; i < n; i++) if (d.mParticipantInfo[i].mIsActive && d.mParticipantInfo[i].mRacePosition == 1) lap = d.mParticipantInfo[i].mCurrentLap;
                if (lap == 0 && d.Player >= 0) lap = d.mParticipantInfo[d.Player].mCurrentLap;
                return "V " + Math.Min(d.mLapsInEvent, lap) + "/" + d.mLapsInEvent;
            }
            return tl >= 0 ? Theme.Clock(tl) : "";
        }

        protected static string SessionName(uint s)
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

        /// <summary>Voltas de diferença entre o carro i e o jogador (positivo = i tem volta a mais).</summary>
        protected static int LapDiff(SharedMemory d, int i)
        {
            ParticipantInfo pi = d.mParticipantInfo[i], pp = d.mParticipantInfo[d.Player];
            float len = Math.Max(1, d.mTrackLength);
            double rel = pi.mCurrentLapDistance - pp.mCurrentLapDistance;
            if (rel > len / 2) rel -= len; else if (rel < -len / 2) rel += len;
            double tc = pi.mLapsCompleted + pi.mCurrentLapDistance / len, tp = pp.mLapsCompleted + pp.mCurrentLapDistance / len;
            return (int)Math.Round(tc - tp - rel / len);
        }
    }
}
