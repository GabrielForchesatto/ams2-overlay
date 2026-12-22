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
    /// Servidor HTTP mínimo, só no próprio PC (127.0.0.1 e ::1): serve as páginas da pasta "transmissao"
    /// e os dados ao vivo. O OBS carrega as páginas como "Fonte de navegador".
    ///   /transmissao/...   arquivos (HTML/CSS/JS/imagens): os da pasta ou, sem ela, os que vão dentro do exe (v5.9.1)
    ///   /api/eventos       fluxo ao vivo (Server-Sent Events, ~10 por segundo)
    ///   /api/estado        estado atual (JSON)
    ///   /api/mapa          traçado da pista aprendido (JSON)
    ///   /api/voltas        sessões gravadas (v5.6, Análise de voltas); /api/voltas/ID = as voltas de uma sessão
    /// </summary>
    public sealed class BroadcastServer : IDisposable
    {
        sealed class Client { public TcpClient C; public NetworkStream S; }

        readonly string root;
        public readonly int Port;
        TcpListener v4, v6;
        volatile bool stop;
        volatile string state = "{\"conectado\":false}";
        volatile string map = "{\"versao\":0,\"pontos\":[]}";
        int stateVer, sentVer = -1;
        readonly List<Client> clients = new List<Client>();
        readonly object gate = new object();
        public string Error { get; private set; }
        public bool Running { get; private set; }
        public int Clients { get { lock (gate) return clients.Count; } }
        public DateTime LastRequest = DateTime.MinValue;
        /// <summary>v5.6: pasta das voltas gravadas (LapRecorder).</summary>
        public string LapsDir;
        /// <summary>
        /// v5.6: a transmissão está desligada pelo usuário e o servidor subiu só para a Análise de voltas: o OBS não recebe nada.
        /// </summary>
        public bool AnalysisOnly;

        public BroadcastServer(string root, int port) { this.root = Path.GetFullPath(root).TrimEnd('\\'); Port = port; }

        public void Start()
        {
            try { v4 = new TcpListener(IPAddress.Loopback, Port); v4.Start(); Accept(v4); }
            catch (Exception ex) { Error = "Porta " + Port + " em uso ou bloqueada (" + ex.Message + ")"; return; }
            try { v6 = new TcpListener(IPAddress.IPv6Loopback, Port); v6.Start(); Accept(v6); } catch { v6 = null; }
            Running = true;
            Thread t = new Thread(Push) { IsBackground = true, Name = "transmissao" };
            t.Start();
        }

        public void SetState(string json) { state = json; Interlocked.Increment(ref stateVer); }
        public void SetMap(string json) { map = json; }

        void Accept(TcpListener l)
        {
            try { l.BeginAcceptTcpClient(OnAccept, l); } catch { }
        }

        void OnAccept(IAsyncResult ar)
        {
            TcpListener l = (TcpListener)ar.AsyncState;
            TcpClient c = null;
            try { c = l.EndAcceptTcpClient(ar); } catch { }
            if (stop) { if (c != null) c.Close(); return; }
            Accept(l);
            if (c != null) ThreadPool.QueueUserWorkItem(_ => Handle(c));
        }

        static string ReadLine(NetworkStream ns)
        {
            StringBuilder sb = new StringBuilder();
            while (sb.Length < 8192)
            {
                int b = ns.ReadByte();
                if (b < 0) return sb.Length > 0 ? sb.ToString() : null;
                if (b == '\n') break;
                if (b != '\r') sb.Append((char)b);
            }
            return sb.ToString();
        }

        void Handle(TcpClient c)
        {
            bool keep = false;
            try
            {
                c.NoDelay = true;
                NetworkStream ns = c.GetStream();
                ns.ReadTimeout = 5000; ns.WriteTimeout = 3000;
                string req = ReadLine(ns);
                if (req == null) return;
                string h;
                while (!string.IsNullOrEmpty(h = ReadLine(ns))) { }
                string[] parts = req.Split(' ');
                if (parts.Length < 2 || (parts[0] != "GET" && parts[0] != "HEAD")) { Reply(ns, "405 Method Not Allowed", "text/plain", Encoding.UTF8.GetBytes("so GET")); return; }
                string path = parts[1];
                int q = path.IndexOf('?');
                if (q >= 0) path = path.Substring(0, q);
                path = Uri.UnescapeDataString(path);
                LastRequest = DateTime.Now;
                if (path == "/api/voltas") { Reply(ns, "200 OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes(LapStore.List(LapsDir)), false); return; }
                if (path.StartsWith("/api/voltas/", StringComparison.Ordinal))
                {
                    string laps = LapStore.Session(LapsDir, path.Substring(12));
                    if (laps == null) Reply(ns, "404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("sessao nao encontrada"), false);
                    else Reply(ns, "200 OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes(laps), false);
                    return;
                }
                if (AnalysisOnly && path != "/transmissao/analise.html") { Reply(ns, "404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("transmissao desligada")); return; }
                if (path == "/api/eventos") { keep = OpenStream(c, ns); return; }
                if (path == "/api/estado") { Reply(ns, "200 OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes(state)); return; }
                if (path == "/api/mapa") { Reply(ns, "200 OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes(map)); return; }
                if (path == "/" || path == "/transmissao" || path == "/transmissao/") { Redirect(ns, "/transmissao/index.html"); return; }
                if (path.StartsWith("/transmissao/", StringComparison.Ordinal)) { ServeFile(ns, path.Substring(13)); return; }
                Reply(ns, "404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("nao encontrado"));
            }
            catch { }
            finally { if (!keep) try { c.Close(); } catch { } }
        }

        bool OpenStream(TcpClient c, NetworkStream ns)
        {
            byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/event-stream; charset=utf-8\r\nCache-Control: no-cache\r\n" +
                                                   "Connection: keep-alive\r\nAccess-Control-Allow-Origin: *\r\n\r\n");
            ns.Write(head, 0, head.Length);
            byte[] first = Encoding.UTF8.GetBytes("retry: 1500\nevent: estado\ndata: " + state + "\n\n");
            ns.Write(first, 0, first.Length);
            lock (gate) clients.Add(new Client { C = c, S = ns });
            return true;
        }

        void Push()
        {
            byte[] ping = Encoding.ASCII.GetBytes(": ping\n\n");
            DateTime lastPing = DateTime.Now;
            while (!stop)
            {
                Thread.Sleep(40);
                byte[] msg = null;
                int v = Thread.VolatileRead(ref stateVer);
                if (v != sentVer) { sentVer = v; msg = Encoding.UTF8.GetBytes("event: estado\ndata: " + state + "\n\n"); }
                else if ((DateTime.Now - lastPing).TotalSeconds > 15) { msg = ping; lastPing = DateTime.Now; }
                if (msg == null) continue;
                List<Client> snap;
                lock (gate) { if (clients.Count == 0) continue; snap = new List<Client>(clients); }
                foreach (Client cl in snap)
                {
                    try { cl.S.Write(msg, 0, msg.Length); }
                    catch
                    {
                        lock (gate) clients.Remove(cl);
                        try { cl.C.Close(); } catch { }
                    }
                }
            }
        }

        static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { ".html", "text/html; charset=utf-8" }, { ".htm", "text/html; charset=utf-8" }, { ".css", "text/css; charset=utf-8" },
            { ".js", "application/javascript; charset=utf-8" }, { ".json", "application/json; charset=utf-8" }, { ".png", "image/png" },
            { ".jpg", "image/jpeg" }, { ".jpeg", "image/jpeg" }, { ".gif", "image/gif" }, { ".svg", "image/svg+xml" },
            { ".webp", "image/webp" }, { ".woff2", "font/woff2" }, { ".ttf", "font/ttf" }, { ".csv", "text/plain; charset=utf-8" } };

        const string EmbeddedPrefix = "transmissao/";
        /// <summary>v5.9.1: páginas dentro do exe (compilar.ps1), pelo nome do arquivo.</summary>
        static readonly Dictionary<string, string> Embedded = ListEmbedded();

        static Dictionary<string, string> ListEmbedded()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string n in typeof(BroadcastServer).Assembly.GetManifestResourceNames())
                if (n.StartsWith(EmbeddedPrefix, StringComparison.Ordinal)) d[n.Substring(EmbeddedPrefix.Length)] = n;
            return d;
        }

        /// <summary>Conteúdo de uma página que vai dentro do exe, ou nulo.</summary>
        internal static byte[] ReadEmbedded(string rel)
        {
            string name;
            if (!Embedded.TryGetValue(rel, out name)) return null;
            using (Stream s = typeof(BroadcastServer).Assembly.GetManifestResourceStream(name))
            using (MemoryStream m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        void ServeFile(NetworkStream ns, string rel)
        {
            if (rel.Length == 0) rel = "index.html";
            string full;
            try { full = Path.GetFullPath(Path.Combine(root, rel.Replace('/', '\\'))); }
            catch { Reply(ns, "400 Bad Request", "text/plain", new byte[0]); return; }
            if (!full.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)) { Reply(ns, "403 Forbidden", "text/plain", new byte[0]); return; }
            if (Directory.Exists(full)) full = Path.Combine(full, "index.html");
            string type;
            if (!Types.TryGetValue(Path.GetExtension(full), out type)) type = "application/octet-stream";
            byte[] body;
            try { body = File.Exists(full) ? File.ReadAllBytes(full) : ReadEmbedded(full.Substring(root.Length + 1).Replace('\\', '/')); }
            catch { Reply(ns, "500 Internal Server Error", "text/plain", new byte[0]); return; }
            if (body == null) { Reply(ns, "404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("arquivo nao encontrado: " + rel)); return; }
            Reply(ns, "200 OK", type, body);
        }

        /// <param name="anyOrigin">Falso nas voltas gravadas: outro site aberto no navegador não consegue ler.</param>
        static void Reply(NetworkStream ns, string status, string type, byte[] body, bool anyOrigin = true)
        {
            byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length +
                                                   "\r\nCache-Control: no-cache\r\n" + (anyOrigin ? "Access-Control-Allow-Origin: *\r\n" : "") + "Connection: close\r\n\r\n");
            ns.Write(head, 0, head.Length);
            if (body.Length > 0) ns.Write(body, 0, body.Length);
            ns.Flush();
        }

        static void Redirect(NetworkStream ns, string to)
        {
            byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 302 Found\r\nLocation: " + to + "\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            ns.Write(head, 0, head.Length);
        }

        public void Dispose()
        {
            stop = true;
            try { if (v4 != null) v4.Stop(); } catch { }
            try { if (v6 != null) v6.Stop(); } catch { }
            lock (gate)
            {
                foreach (Client cl in clients) try { cl.C.Close(); } catch { }
                clients.Clear();
            }
            Running = false;
        }
    }
}
