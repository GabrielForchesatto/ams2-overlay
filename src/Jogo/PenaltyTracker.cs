using System;
using System.Collections.Generic;

namespace AMS2Overlay
{
    /// <summary>
    /// Punições de todos os pilotos na sessão (v2.4). O jogo só publica o estado de agora: drive-through ou stop &amp; go
    /// pendente (mPitSchedule / mPitSchedules), bandeira preta e branca (advertência), preta (desclassificado) e volta
    /// invalidada. O que ele não publica (quantas voltas inválidas, advertências e punições cumpridas) é contado aqui,
    /// pelas mudanças de estado. Zera a cada sessão; se o overlay abrir no meio, conta dali em diante.
    /// </summary>
    public sealed class PenaltyTracker
    {
        public sealed class Car
        {
            public string Name;
            /// <summary>Contadores da sessão.</summary>
            public int Invalid, Warnings, Served;
            /// <summary>Estado de agora: "DT", "SG" ou "" (punição pendente); advertência e desclassificação.</summary>
            public string Pending = "";
            public bool Warned, Dsq, LapInvalid;
            /// <summary>A punição de agora numa etiqueta: "DSQ", "DT", "SG", "ADV" ou "" (a mais grave primeiro). TV, OBS e Classificação.</summary>
            public string Tag { get { return Dsq ? "DSQ" : (Pending.Length > 0 ? Pending : (Warned ? "ADV" : "")); } }
            /// <summary>Quando (relógio do Tracker) a volta atual foi invalidada; -1 se não foi.</summary>
            public double InvalidAt = -1;
            internal uint countedLap = uint.MaxValue, pitLap = uint.MaxValue;
        }

        /// <summary>Acontecimento para a lista da TV. Tipo: DT, SG, ADV, DSQ ou OK (cumpriu).</summary>
        public sealed class Item { public string Name, Tipo, Texto; public uint Volta; public double T; }

        readonly Dictionary<string, Car> cars = new Dictionary<string, Car>(StringComparer.Ordinal);
        public readonly List<Item> Log = new List<Item>();
        string key;

        public Car Get(string name)
        {
            Car c;
            return name != null && cars.TryGetValue(name, out c) ? c : null;
        }

        public void Update(SharedMemory d, string sessionKey, double now)
        {
            if (sessionKey != key) { key = sessionKey; cars.Clear(); Log.Clear(); }
            int n = Math.Min(d.mNumParticipants, SM.MAX);
            int me = d.Player;
            for (int i = 0; i < n; i++)
            {
                ParticipantInfo p = d.mParticipantInfo[i];
                if (!p.mIsActive) continue;
                string nm = d.Name(i);
                if (nm.Length == 0) continue;
                Car c;
                if (!cars.TryGetValue(nm, out c)) { c = new Car { Name = nm }; cars[nm] = c; }

                // o jogador tem campos próprios (mais certos); os outros vêm das listas por participante
                uint sched = i == me ? d.mPitSchedule : (d.mPitSchedules != null ? d.mPitSchedules[i] : 0);
                uint flag = i == me ? d.mHighestFlagColour : (d.mHighestFlagColours != null ? d.mHighestFlagColours[i] : 0);
                bool invalid = i == me ? d.mLapInvalidated : (d.mLapsInvalidated != null && d.mLapsInvalidated[i] != 0);
                uint rs = d.mRaceStates != null ? d.mRaceStates[i] : 0;

                // volta invalidada: conta uma vez por volta. A volta que passou pelos boxes (saída do box, volta de entrada)
                // não conta: o jogo a marca inválida para todo mundo e o contador virava 1 para todos (visto em 14/11, v2.6).
                if (d.mPitModes != null && d.mPitModes[i] != SM.PIT_NONE) c.pitLap = p.mCurrentLap;
                bool pitLapNow = c.pitLap == p.mCurrentLap;
                c.LapInvalid = invalid && !pitLapNow;
                if (invalid && !pitLapNow && c.countedLap != p.mCurrentLap) { c.Invalid++; c.countedLap = p.mCurrentLap; c.InvalidAt = now; }

                bool dsq = rs == SM.RACESTATE_DISQUALIFIED || flag == SM.FLAG_BLACK;
                if (dsq && !c.Dsq) Add(nm, "DSQ", "Desclassificado", p.mCurrentLap, now);
                c.Dsq = dsq;

                bool warned = flag == SM.FLAG_BLACK_AND_WHITE;
                if (warned && !c.Warned) { c.Warnings++; Add(nm, "ADV", "Advertência por conduta", p.mCurrentLap, now); }
                c.Warned = warned;

                // drive-through (7 = drive-through com a vaga do box ocupada) ou stop & go
                string pend = sched == SM.PITSCHED_DRIVE_THROUGH || sched == 7 ? "DT" : (sched == SM.PITSCHED_STOP_GO ? "SG" : "");
                if (pend != c.Pending)
                {
                    if (pend.Length > 0) Add(nm, pend, pend == "DT" ? "Drive-through pendente" : "Stop & go pendente", p.mCurrentLap, now);
                    else if (!dsq) { c.Served++; Add(nm, "OK", c.Pending == "DT" ? "Cumpriu o drive-through" : "Cumpriu o stop & go", p.mCurrentLap, now); }
                    c.Pending = pend;
                }
            }
        }

        void Add(string name, string tipo, string texto, uint volta, double now)
        {
            Log.Add(new Item { Name = name, Tipo = tipo, Texto = texto, Volta = volta, T = now });
            if (Log.Count > 40) Log.RemoveAt(0);
        }

        /// <summary>
        /// Linhas da lista da TV, da mais nova para a mais antiga: punição ainda pendente, desclassificação,
        /// advertência do último minuto e "cumpriu" dos últimos 30 s.
        /// </summary>
        public List<Item> Active(double now, int max)
        {
            List<Item> l = new List<Item>();
            for (int k = Log.Count - 1; k >= 0 && l.Count < max; k--)
            {
                Item it = Log[k];
                Car c = Get(it.Name);
                if (c == null) continue;
                bool newest = true; // só a linha mais nova de cada piloto
                foreach (Item o in l) if (o.Name == it.Name) { newest = false; break; }
                if (!newest) continue;
                bool show = (it.Tipo == "DT" || it.Tipo == "SG") ? c.Pending == it.Tipo
                          : it.Tipo == "DSQ" ? c.Dsq
                          : it.Tipo == "ADV" ? now - it.T <= 60
                          : now - it.T <= 30; // OK
                if (show) l.Add(it);
            }
            return l;
        }
    }
}
