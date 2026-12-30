using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace AMS2Overlay
{
    /// <summary>Arquivo overlay.ini simples: [secao] chave=valor.</summary>
    public sealed class Config
    {
        readonly string path;
        readonly List<string> order = new List<string>();
        readonly Dictionary<string, Dictionary<string, string>> data = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        public string Path { get { return path; } }

        public Config(string path) { this.path = path; Load(); }

        public void Load()
        {
            data.Clear(); order.Clear();
            if (!File.Exists(path)) return;
            string sec = "geral";
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith(";") || l.StartsWith("#")) continue;
                if (l.StartsWith("[") && l.EndsWith("]")) { sec = l.Substring(1, l.Length - 2).Trim(); continue; }
                int eq = l.IndexOf('=');
                if (eq <= 0) continue;
                Set(sec, l.Substring(0, eq).Trim(), l.Substring(eq + 1).Trim());
            }
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; AMS2 Overlay - configuracao. Pode editar com o programa fechado ou usar 'Recarregar configuracao'.");
                foreach (string s in order)
                {
                    sb.AppendLine();
                    sb.AppendLine("[" + s + "]");
                    foreach (KeyValuePair<string, string> kv in data[s]) sb.AppendLine(kv.Key + "=" + kv.Value);
                }
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception) { }
        }

        public void Set(string sec, string key, string val)
        {
            Dictionary<string, string> d;
            if (!data.TryGetValue(sec, out d))
            {
                d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                data[sec] = d; order.Add(sec);
            }
            d[key] = val;
        }
        public void Set(string sec, string key, float v) { Set(sec, key, v.ToString("0.###", CultureInfo.InvariantCulture)); }
        public void Set(string sec, string key, int v) { Set(sec, key, v.ToString(CultureInfo.InvariantCulture)); }
        public void Set(string sec, string key, bool v) { Set(sec, key, v ? "1" : "0"); }

        /// <summary>Tira a seção inteira.</summary>
        public void RemoveSection(string sec)
        {
            if (!data.ContainsKey(sec)) return;
            data.Remove(sec);
            order.RemoveAll(s => string.Equals(s, sec, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Tira uma chave da seção.</summary>
        public void RemoveKey(string sec, string key)
        {
            Dictionary<string, string> d;
            if (data.TryGetValue(sec, out d)) d.Remove(key);
        }

        /// <summary>Nomes das seções, na ordem do arquivo.</summary>
        public string[] Sections() { return order.ToArray(); }

        public bool Has(string sec, string key)
        {
            Dictionary<string, string> d;
            return data.TryGetValue(sec, out d) && d.ContainsKey(key);
        }

        public string Get(string sec, string key, string def)
        {
            Dictionary<string, string> d; string v;
            if (data.TryGetValue(sec, out d) && d.TryGetValue(key, out v)) return v;
            Set(sec, key, def); // registra o padrão para aparecer no arquivo
            return def;
        }
        public float GetF(string sec, string key, float def)
        {
            float v;
            return float.TryParse(Get(sec, key, def.ToString("0.###", CultureInfo.InvariantCulture)).Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }
        public int GetI(string sec, string key, int def)
        {
            int v;
            return int.TryParse(Get(sec, key, def.ToString(CultureInfo.InvariantCulture)), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }
        public bool GetB(string sec, string key, bool def)
        {
            string s = Get(sec, key, def ? "1" : "0").ToLowerInvariant();
            return s == "1" || s == "true" || s == "sim";
        }
    }
}
