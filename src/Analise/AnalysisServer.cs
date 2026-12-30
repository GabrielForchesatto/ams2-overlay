using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace AMS2Overlay
{
    /// <summary>
    /// Servidor HTTP mínimo da Análise de voltas, só no próprio PC (127.0.0.1 e ::1). Sobe quando a análise é aberta.
    ///   /analise.html      a página, que vai dentro do exe (compilar.ps1)
    ///   /api/voltas        sessões gravadas (LapRecorder); /api/voltas/ID = as voltas de uma sessão
    /// Nenhuma resposta libera a leitura para outros sites abertos no navegador.
    /// </summary>
    public sealed class AnalysisServer : IDisposable
    {
        const string Page = "/analise.html", OldPage = "/transmissao/analise.html"; // OldPage: endereço até a 5.9.2
        const string Html = "text/html; charset=utf-8", Json = "application/json; charset=utf-8", Text = "text/plain; charset=utf-8";

        public readonly int Port;
        readonly string lapsDir;
        TcpListener v4, v6;
        volatile bool stop;
        public string Error { get; private set; }
        public bool Running { get; private set; }
        public string Url { get { return "http://localhost:" + Port + Page; } }

        public AnalysisServer(int port, string lapsDir) { Port = port; this.lapsDir = lapsDir; }

        public void Start()
        {
            try { v4 = new TcpListener(IPAddress.Loopback, Port); v4.Start(); Accept(v4); }
            catch (Exception ex) { Error = "Porta " + Port + " em uso ou bloqueada (" + ex.Message + ")"; return; }
            try { v6 = new TcpListener(IPAddress.IPv6Loopback, Port); v6.Start(); Accept(v6); } catch { v6 = null; }
            Running = true;
        }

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
            try
            {
                c.NoDelay = true;
                NetworkStream ns = c.GetStream();
                ns.ReadTimeout = 5000; ns.WriteTimeout = 3000;
                string req = ReadLine(ns);
                if (req == null) return;
                while (!string.IsNullOrEmpty(ReadLine(ns))) { }
                string[] parts = req.Split(' ');
                if (parts.Length < 2 || (parts[0] != "GET" && parts[0] != "HEAD")) { Reply(ns, "405 Method Not Allowed", Text, "so GET"); return; }
                string path = parts[1];
                int q = path.IndexOf('?');
                if (q >= 0) path = path.Substring(0, q);
                path = Uri.UnescapeDataString(path);
                if (path == "/api/voltas") { Reply(ns, "200 OK", Json, LapStore.List(lapsDir)); return; }
                if (path.StartsWith("/api/voltas/", StringComparison.Ordinal))
                {
                    string laps = LapStore.Session(lapsDir, path.Substring(12));
                    if (laps == null) Reply(ns, "404 Not Found", Text, "sessao nao encontrada"); else Reply(ns, "200 OK", Json, laps);
                    return;
                }
                if (path == "/" || path == Page || path == OldPage) { Reply(ns, "200 OK", Html, PageHtml()); return; }
                Reply(ns, "404 Not Found", Text, "nao encontrado");
            }
            catch { }
            finally { try { c.Close(); } catch { } }
        }

        /// <summary>A página que vai dentro do exe.</summary>
        internal static string PageHtml()
        {
            using (Stream s = typeof(AnalysisServer).Assembly.GetManifestResourceStream("analise.html"))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
        }

        static void Reply(NetworkStream ns, string status, string type, string text)
        {
            byte[] body = Encoding.UTF8.GetBytes(text);
            byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length +
                                                   "\r\nCache-Control: no-cache\r\nConnection: close\r\n\r\n");
            ns.Write(head, 0, head.Length);
            if (body.Length > 0) ns.Write(body, 0, body.Length);
            ns.Flush();
        }

        public void Dispose()
        {
            stop = true;
            try { if (v4 != null) v4.Stop(); } catch { }
            try { if (v6 != null) v6.Stop(); } catch { }
            Running = false;
        }
    }
}
