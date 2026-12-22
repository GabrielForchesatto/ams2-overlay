using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Microsoft.Win32;

namespace AMS2Overlay
{
    /// <summary>
    /// v3.4: as configurações do usuário sobrevivem à atualização.
    /// - Cada abertura anota a pasta do programa em HKCU\Software\AMS2Overlay ("pasta").
    /// - Aberto numa pasta sem overlay.ini (versão nova extraída em outro lugar), copia da pasta anotada o overlay.ini e,
    ///   sem sobrescrever nada, os mapas aprendidos, as melhores voltas e o pilotos.csv. A pasta antiga fica intacta.
    /// - Exportar/Importar (.ams2cfg, um zip): backup, troca de PC ou mandar um layout pronto. Uma seção [licenca],
    ///   deixada por versões antigas, nunca vai no arquivo.
    /// Custo: uma leitura do registro ao abrir; nada por quadro.
    /// </summary>
    static class ConfigTransfer
    {
        const string RegPath = @"Software\AMS2Overlay";
        static readonly string RegValue = Program.Teste ? "pasta_teste" : "pasta"; // v4.1: cada canal lembra a sua pasta
        /// <summary>Pastas de dados do usuário (relativas à pasta do programa), copiadas sem sobrescrever.</summary>
        static readonly string[] DataDirs = { "mapas", "melhores-voltas" };
        /// <summary>v5.6: voltas gravadas. Vêm da pasta anterior na atualização; não entram no Exportar (podem passar de 100 MB).</summary>
        const string LapsFolder = "voltas";
        const string PilotsFile = @"transmissao\pilotos.csv";

        static string Norm(string dir) { return Path.GetFullPath(dir).TrimEnd('\\'); }

        public static string LastFolder()
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegPath)) return k == null ? null : k.GetValue(RegValue) as string; }
            catch { return null; }
        }

        /// <summary>Anota esta pasta como a do overlay (só grava se mudou).</summary>
        public static void Remember(string baseDir)
        {
            try
            {
                string me = Norm(baseDir);
                string last = LastFolder();
                if (last != null && string.Equals(Norm(last), me, StringComparison.OrdinalIgnoreCase)) return;
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RegPath)) k.SetValue(RegValue, me, RegistryValueKind.String);
            }
            catch { }
        }

        /// <summary>
        /// Pasta nova sem overlay.ini: traz as configurações da pasta anotada. Devolve a pasta de onde importou, ou nulo.
        /// </summary>
        public static string ImportFromPrevious(string baseDir)
        {
            if (File.Exists(Path.Combine(baseDir, "overlay.ini"))) return null; // caso normal: nada a procurar
            return ImportFromPrevious(baseDir, FindPrevious(baseDir, LastFolder(), RunKeyExe(), DefaultFolders()));
        }

        static string RunKeyExe()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    string v = k == null ? null : k.GetValue(Program.Teste ? "AMS2Overlay Teste" : "AMS2Overlay") as string;
                    if (string.IsNullOrEmpty(v)) return null;
                    v = v.Trim();
                    if (v.StartsWith("\"")) { int q = v.IndexOf('"', 1); return q > 1 ? v.Substring(1, q - 1) : null; }
                    int sp = v.IndexOf(' ');
                    return sp > 0 ? v.Substring(0, sp) : v;
                }
            }
            catch { return null; }
        }

        static string[] DefaultFolders()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return new[] { Path.Combine(docs, "AMS2Overlay"), Path.Combine(Path.Combine(docs, "AMS2Overlay"), "AMS2Overlay") };
        }

        /// <summary>
        /// A pasta da versão anterior: a anotada no registro (3.4+); sem ela (vindo da 3.3), a do "Iniciar com o Windows",
        /// as pastas vizinhas (e as vizinhas da pasta de cima, com ou sem a subpasta AMS2Overlay) e Documentos\AMS2Overlay.
        /// Só vale pasta com AMS2Overlay.exe e overlay.ini; entre várias, a de overlay.ini mais recente.
        /// </summary>
        public static string FindPrevious(string baseDir, string registered, string runExe, IEnumerable<string> extra)
        {
            string me = Norm(baseDir);
            Func<string, bool> valid = d =>
            {
                try
                {
                    return !string.IsNullOrEmpty(d) && !string.Equals(Norm(d), me, StringComparison.OrdinalIgnoreCase) &&
                           File.Exists(Path.Combine(d, "overlay.ini")) && File.Exists(Path.Combine(d, "AMS2Overlay.exe"));
                }
                catch { return false; }
            };
            if (valid(registered)) return Norm(registered);
            List<string> cands = new List<string>();
            try { if (!string.IsNullOrEmpty(runExe)) cands.Add(Path.GetDirectoryName(runExe)); } catch { }
            if (extra != null) cands.AddRange(extra);
            string parent = Path.GetDirectoryName(me);
            string grand = parent == null ? null : Path.GetDirectoryName(parent);
            foreach (string root in new[] { parent, grand })
            {
                if (root == null) continue;
                try
                {
                    foreach (string sub in Directory.GetDirectories(root)) { cands.Add(sub); cands.Add(Path.Combine(sub, "AMS2Overlay")); }
                }
                catch { }
            }
            string best = null; DateTime bestT = DateTime.MinValue;
            foreach (string c in cands)
            {
                if (!valid(c)) continue;
                DateTime t = File.GetLastWriteTimeUtc(Path.Combine(c, "overlay.ini"));
                if (t > bestT) { bestT = t; best = Norm(c); }
            }
            return best;
        }

        public static string ImportFromPrevious(string baseDir, string prev)
        {
            try
            {
                string ini = Path.Combine(baseDir, "overlay.ini");
                if (File.Exists(ini) || string.IsNullOrEmpty(prev) || !Directory.Exists(prev)) return null;
                if (string.Equals(Norm(prev), Norm(baseDir), StringComparison.OrdinalIgnoreCase)) return null;
                string prevIni = Path.Combine(prev, "overlay.ini");
                if (!File.Exists(prevIni)) return null;
                File.Copy(prevIni, ini, false);
                foreach (string d in DataDirs) CopyMissing(Path.Combine(prev, d), Path.Combine(baseDir, d));
                CopyMissing(Path.Combine(prev, LapsFolder), Path.Combine(baseDir, LapsFolder));
                CopyFileIfMissing(Path.Combine(prev, PilotsFile), Path.Combine(baseDir, PilotsFile));
                return Norm(prev);
            }
            catch { return null; }
        }

        static int CopyMissing(string from, string to)
        {
            if (!Directory.Exists(from)) return 0;
            int n = 0;
            foreach (string f in Directory.GetFiles(from))
                if (CopyFileIfMissing(f, Path.Combine(to, Path.GetFileName(f)))) n++;
            return n;
        }

        static bool CopyFileIfMissing(string from, string to)
        {
            if (!File.Exists(from) || File.Exists(to)) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(from, to, false);
            return true;
        }

        /// <summary>O ini sem a seção [licenca], que versões antigas gravavam.</summary>
        static string WithoutOldKeys(string iniText)
        {
            StringBuilder sb = new StringBuilder();
            bool skip = false;
            foreach (string raw in iniText.Replace("\r\n", "\n").Split('\n'))
            {
                string l = raw.Trim();
                if (l.StartsWith("[") && l.EndsWith("]")) skip = string.Equals(l.Substring(1, l.Length - 2).Trim(), "licenca", StringComparison.OrdinalIgnoreCase);
                if (!skip) sb.Append(raw).Append("\r\n");
            }
            return sb.ToString();
        }

        /// <summary>Exporta para um .ams2cfg (zip): overlay.ini, mapas, melhores voltas e pilotos.csv.</summary>
        public static int Export(string baseDir, Config cfg, string file)
        {
            cfg.Save();
            if (File.Exists(file)) File.Delete(file);
            int n = 0;
            using (ZipArchive z = ZipFile.Open(file, ZipArchiveMode.Create))
            {
                AddText(z, "overlay.ini", WithoutOldKeys(File.ReadAllText(cfg.Path, Encoding.UTF8))); n++;
                AddText(z, "ams2cfg.txt", "AMS2 Overlay - configuracoes exportadas\r\nversao=" + Program.Version + "\r\ndata=" +
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + "\r\n");
                foreach (string d in DataDirs)
                {
                    string dir = Path.Combine(baseDir, d);
                    if (!Directory.Exists(dir)) continue;
                    foreach (string f in Directory.GetFiles(dir)) { z.CreateEntryFromFile(f, d + "/" + Path.GetFileName(f)); n++; }
                }
                string pil = Path.Combine(baseDir, PilotsFile);
                if (File.Exists(pil)) { z.CreateEntryFromFile(pil, PilotsFile.Replace('\\', '/')); n++; }
            }
            return n;
        }

        static void AddText(ZipArchive z, string name, string text)
        {
            ZipArchiveEntry e = z.CreateEntry(name);
            using (StreamWriter w = new StreamWriter(e.Open(), new UTF8Encoding(false))) w.Write(text);
        }

        /// <summary>Resultado de uma importação, para a mensagem do painel.</summary>
        public sealed class ImportResult { public bool Ok; public string Error = ""; public int NewFiles; public string Backup = ""; }

        /// <summary>
        /// Importa um .ams2cfg: o overlay.ini atual vai para overlay.ini.antes-importar e é trocado pelo do arquivo, mantendo
        /// Mapas, melhores voltas e pilotos.csv entram só onde ainda não existem.
        /// </summary>
        public static ImportResult Import(string baseDir, Config cfg, string file)
        {
            ImportResult r = new ImportResult();
            try
            {
                using (ZipArchive z = ZipFile.OpenRead(file))
                {
                    ZipArchiveEntry iniE = z.GetEntry("overlay.ini");
                    if (iniE == null) { r.Error = "O arquivo não tem um overlay.ini (não é uma exportação do AMS2 Overlay)."; return r; }
                    string text;
                    using (StreamReader rd = new StreamReader(iniE.Open(), Encoding.UTF8)) text = rd.ReadToEnd();

                    string ini = cfg.Path;
                    cfg.Save();
                    r.Backup = ini + ".antes-importar";
                    File.Copy(ini, r.Backup, true);
                    File.WriteAllText(ini, WithoutOldKeys(text), new UTF8Encoding(false));
                    Config n = new Config(ini);
                    n.Save();

                    string root = Norm(baseDir) + "\\";
                    foreach (ZipArchiveEntry e in z.Entries)
                    {
                        string name = e.FullName.Replace('/', '\\');
                        if (name.Length == 0 || name.EndsWith("\\")) continue;
                        bool allowed = name.Equals(PilotsFile, StringComparison.OrdinalIgnoreCase);
                        foreach (string d in DataDirs) if (name.StartsWith(d + "\\", StringComparison.OrdinalIgnoreCase) && name.IndexOf('\\', d.Length + 1) < 0) allowed = true;
                        if (!allowed) continue;
                        string dest = Path.GetFullPath(Path.Combine(baseDir, name));
                        if (!dest.StartsWith(root, StringComparison.OrdinalIgnoreCase) || File.Exists(dest)) continue; // nada fora da pasta, nada sobrescrito
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        e.ExtractToFile(dest, false);
                        r.NewFiles++;
                    }
                }
                r.Ok = true;
            }
            catch (Exception ex) { r.Error = "Não deu para importar: " + ex.Message; }
            return r;
        }
    }
}
