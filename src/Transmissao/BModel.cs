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
    /// <summary>Um carro no modelo da transmissão.</summary>
    public sealed class BCar
    {
        public int I, Paradas, Setor;
        public uint Pos, Volta, Completas;
        public string Nome, Sigla, Numero, CorHex, Classe, Carro, Gap, Int, Ultima, UltimaTipo, Melhor, Estado;
        public System.Drawing.Color Cor;
        public double IntS;
        public bool MelhorSessao, NoMapa;
        public int? Ganho;
        public float D, X, Y;
        public bool Fora { get { return Estado == "abandono" || Estado == "desclassificado"; } }
        /// <summary>Parado na garagem (v3.5): no treino e na classificação online, quem não está na pista.</summary>
        public bool Garagem;
        /// <summary>Está correndo (v3.5): não abandonou, não foi desclassificado e não está na garagem. Parada no box conta como correndo.</summary>
        public bool Correndo { get { return !Fora && !Garagem; } }
        /// <summary>Punição de agora (v2.4): "DT", "SG", "ADV", "DSQ" ou ""; e voltas invalidadas na sessão.</summary>
        public string Punicao = "";
        public int Invalidas;
    }

    /// <summary>v5.2: S1, S2, S3 e VOLTA do carro em foco. Cor: "roxo", "verde", "amarelo" ou "" (branco). Atual: setor correndo (-1: nenhum).</summary>
    public sealed class BSectors
    {
        public readonly string[] T = { "–", "–", "–", "–" };
        public readonly string[] Cor = { "", "", "", "" };
        public int Atual = -1;
        /// <summary>v5.5: diferença para o líder ("+0.300", "-0.128" ou "–") e se foi mais lento ("mais"), mais rápido ("menos") ou "igual".</summary>
        public readonly string[] Dif = { "–", "–", "–", "–" };
        public readonly string[] DifTipo = { "", "", "", "" };
    }

    /// <summary>v5.5: alerta de volta melhor (treino e classificação): o piloto, o S1 + S2 desta volta e as diferenças, já em texto.</summary>
    public sealed class BImprove
    {
        public int I;
        public string Parcial = "", Ganho = "", VsP1 = "", Alvo = "";
        /// <summary>"mais" (mais lento que o P1), "menos" (mais rápido) ou "" (sem P1, ou ele é o P1).</summary>
        public string VsP1Tipo = "";
        /// <summary>Roxo: pode fazer a pole (ou o P1 melhorando a pole).</summary>
        public bool Pole;
    }

    public sealed class BEvent { public int Id; public string Tipo, Titulo, Texto; public double Idade; }

    /// <summary>Linha da lista de punições da TV. Tipo: DT, SG, ADV, DSQ ou OK (cumpriu).</summary>
    public sealed class BPen { public string Nome, Tipo, Texto; public uint Volta; public double Idade; }

    /// <summary>Tudo o que os gráficos de transmissão mostram, num instante.</summary>
    public sealed class BModel
    {
        public bool Conectado, Demo, Corrida, Finalizada, Resultado;
        /// <summary>v5.1: classificação com sigla (true) ou nome inteiro; flechas de posições ganhas ligadas.</summary>
        public bool Siglas = true, Posicoes = true;
        /// <summary>v5.2: setores da volta do carro em foco (null sem dados); linhas do quadro completo (opção da tela, o OBS segue).</summary>
        public BSectors Setores;
        /// <summary>v5.5: alerta de volta melhor (null: ninguém em volta melhor no setor 3, ou é corrida).</summary>
        public BImprove VoltaMelhor;
        public int LinhasQuadro = 12;
        public double T, Restante = -1, BGap;
        public string Titulo = "", CorHex = "#1ca6ff", TorreModo = "alternar", Tipo = "", Pista = "", Bandeira = "";
        /// <summary>Partes da barra da sessão que aparecem (opções do widget tv_sessao).</summary>
        public bool BarraBandeira = true, BarraTitulo = true, BarraSessao = true, BarraPista = true;
        public System.Drawing.Color Cor = Theme.Accent;
        public float BatalhaLimite = 1, Chuva, Ar, Asfalto, Vento; // Vento em km/h
        public uint Volta, Voltas, BPos;
        public int Foco = -1, BFrente = -1, BTras = -1, MapaVersao;
        public TrackMap Map;
        public readonly List<BCar> Lista = new List<BCar>();
        public readonly List<BEvent> Eventos = new List<BEvent>();
        public readonly List<BPen> Punicoes = new List<BPen>();

        public BCar Car(int i) { foreach (BCar c in Lista) if (c.I == i) return c; return null; }
        public int IndexOf(int i) { for (int k = 0; k < Lista.Count; k++) if (Lista[k].I == i) return k; return -1; }
    }
}
