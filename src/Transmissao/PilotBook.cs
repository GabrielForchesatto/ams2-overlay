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
    /// <summary>Nomes da liga: "transmissao\pilotos.csv" com nome_no_jogo;nome_na_tv;sigla;numero;cor (opcional).</summary>
    public sealed class PilotBook
    {
        public sealed class Entry { public string Nome, Sigla, Numero, Cor; }
        readonly string file;
        DateTime stamp = DateTime.MinValue, checkedAt = DateTime.MinValue;
        Dictionary<string, Entry> map = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public PilotBook(string file) { this.file = file; }

        public Entry Get(string gameName)
        {
            if ((DateTime.Now - checkedAt).TotalSeconds > 5) Reload();
            Entry e;
            return map.TryGetValue(gameName.Trim(), out e) ? e : null;
        }

        void Reload()
        {
            checkedAt = DateTime.Now;
            try
            {
                if (!File.Exists(file)) { map.Clear(); return; }
                DateTime t = File.GetLastWriteTimeUtc(file);
                if (t == stamp) return;
                stamp = t;
                Dictionary<string, Entry> m = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
                foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string l = raw.Trim();
                    if (l.Length == 0 || l.StartsWith("#") || l.StartsWith("nome_no_jogo", StringComparison.OrdinalIgnoreCase)) continue;
                    string[] p = l.Split(';');
                    if (p.Length < 2 || p[0].Trim().Length == 0) continue;
                    m[p[0].Trim()] = new Entry
                    {
                        Nome = p[1].Trim(),
                        Sigla = p.Length > 2 ? p[2].Trim().ToUpperInvariant() : "",
                        Numero = p.Length > 3 ? p[3].Trim() : "",
                        Cor = p.Length > 4 ? p[4].Trim() : ""
                    };
                }
                map = m;
            }
            catch { }
        }
    }
}
