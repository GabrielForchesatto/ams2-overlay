using System;
using System.Collections.Generic;

namespace AMS2Overlay
{
    /// <summary>
    /// v7.0: tira do overlay.ini o que era dos gráficos de transmissão (saíram do overlay), sem mexer nos widgets do piloto.
    /// Vale também para um .ams2cfg exportado por uma versão antiga. A porta da Análise de voltas morava em [transmissao].
    /// </summary>
    static class BroadcastCleanup
    {
        static readonly string[] Geral = { "modo", "demo_tv", "demo_tv_modo", "demo_tv_demo", "migr_tempos_jogo", "migr_sigla", "migr_setores", "migr_setores_lider" };
        static readonly string[] Atalhos = { "resultado", "sigla_nome", "modo" };

        static bool Old(string sec)
        {
            return sec.StartsWith("tv_", StringComparison.OrdinalIgnoreCase) || sec.Equals("transmissao", StringComparison.OrdinalIgnoreCase) ||
                   sec.Equals("batalha_pistas", StringComparison.OrdinalIgnoreCase);
        }

        public static bool Needed(Config cfg)
        {
            foreach (string s in cfg.Sections()) if (Old(s)) return true;
            foreach (string k in Geral) if (cfg.Has("geral", k)) return true;
            foreach (string k in Atalhos) if (cfg.Has("atalhos", k)) return true;
            return false;
        }

        public static void Run(Config cfg)
        {
            if (cfg.Has("transmissao", "porta") && !cfg.Has("analise", "porta")) cfg.Set("analise", "porta", cfg.GetI("transmissao", "porta", 8790));
            foreach (string s in cfg.Sections()) if (Old(s)) cfg.RemoveSection(s);
            foreach (string k in Geral) cfg.RemoveKey("geral", k);
            foreach (string k in Atalhos) cfg.RemoveKey("atalhos", k);
            cfg.Save();
        }
    }
}
