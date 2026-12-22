# AMS2 Overlay

[English](README.md) · Parte de [Ideias de AMS2 para a Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza/blob/main/README.pt-BR.md)

Telemetria na tela, gráficos de TV e análise de voltas para o Automobilista 2, lidos da memória compartilhada do próprio jogo. Um programa pequeno para Windows, sem instalação.

![Página de análise de voltas](docs/img/analise-de-voltas.png)

*Análise com as voltas simuladas de [`amostras/voltas`](amostras/voltas).*

## O que fiz e por quê

| O quê | Por quê |
|---|---|
| **Relativo e classificação** com diferenças, última volta, melhor volta e a punição atual de cada piloto (DT, SG, advertência, DSQ) | Você vê quem ainda tem punição para cumprir antes de decidir se vale defender a posição |
| **Delta** com previsão da volta e volta ideal (soma dos melhores setores) | Mostra quanto ainda dá para tirar, setor a setor, sem sair da pista |
| **Combustível** estimado desde a primeira volta e lembrado por pista e carro | Você sabe se chega ao fim antes de completar o primeiro stint |
| **Painel de páginas** (relativo, tempos, pneus, combustível, pista, estratégia) trocadas no d-pad do volante | Tudo num lugar só, sem tirar a mão do volante, no estilo do MFD do Le Mans Ultimate |
| **Punições**: drive-through, stop & go, advertências, voltas inválidas | A punição pendente fica na tela até ser cumprida, então ninguém é desclassificado por não ter visto a mensagem |
| **Gráficos de TV** na tela ou em páginas para o OBS: torre, piloto em foco com setores ao vivo, batalha, mapa, eventos, punições, barra da sessão | Transmitimos corridas de liga e precisávamos mostrar diferenças, disputas e punições para quem assiste |
| **Aviso de volta melhor** na classificação, quando o piloto entra no setor 3 à frente da melhor volta dele | Dá tempo de trocar a câmera antes de a volta acabar |
| **Análise de voltas**: duas voltas comparadas curva a curva, com os dois carros na pista no mesmo instante | Diz onde o tempo foi perdido e por quê ("você freou 7 m antes e passou 1 km/h mais devagar"), sem depender de o piloto ler gráfico |

![Widgets de pilotagem](docs/img/widgets-pilotagem.png)

![Widgets de TV](docs/img/widgets-transmissao.png)

## O que a Reiza poderia levar para o jogo

1. Coluna de punição na classificação e aviso fixo enquanto houver punição pendente.
2. Relativo, volta ideal e combustível até o fim como elementos nativos do HUD.
3. Modo de transmissão na visão de espectador: torre, batalha, piloto em foco com setores.
4. Comparação de voltas depois da sessão. O jogo já tem os dados; aqui cada volta ocupa 32 KB.
5. Na memória compartilhada: previsão do tempo, diferença para cada carro, bordas da pista, pneus dos outros carros, punições em segundos e avisos de limite de pista. Hoje nada disso é publicado.
6. Atalhos globais: com o jogo na frente, os atalhos do Windows param de funcionar (inclusive o Print Screen e o `RegisterHotKey`). Tivemos de ler o teclado direto para contornar.

## Baixar

Em [Releases](https://github.com/GabrielForchesatto/ams2-overlay/releases/latest):

- `AMS2Overlay-5.9.zip`: o programa com 31 mapas de pista, as páginas do OBS e um arquivo de voltas de exemplo. Recomendado.
- `AMS2Overlay.exe`: só o programa. Os widgets funcionam; as páginas do OBS e a análise de voltas precisam da pasta `transmissao` do zip ao lado dele.
- `Source code (zip)`: o projeto inteiro.

Windows 10 ou 11. O .exe não é assinado, então o SmartScreen pode avisar na primeira vez: **Mais informações › Executar assim mesmo**.

## Primeiro uso

1. No AMS2: **Opções › Sistema › Memória compartilhada = Project CARS 2**.
2. No AMS2: **Opções › Vídeo › Modo de exibição = Janela sem bordas** (em tela cheia nenhum overlay aparece).
3. Abra o `AMS2Overlay.exe`, destrave os widgets (Ctrl+Q), arraste para o lugar e trave de novo.
4. OBS: crie uma fonte de navegador com `http://localhost:8790/transmissao/index.html`, que lista todas as páginas.

## Amostras

- [`amostras/voltas`](amostras/voltas): voltas simuladas em Interlagos. Copie o arquivo para uma pasta `voltas` ao lado do .exe e abra **Análise de voltas** no Início.
- [`transmissao/pilotos.exemplo.csv`](transmissao/pilotos.exemplo.csv): nomes, siglas, números e cores para a transmissão de uma liga.
- [`mapas`](mapas): 31 traçados aprendidos pelas posições dos carros.

## Compilar e testar

Usa o compilador C# que já vem no Windows (.NET Framework 4). Nada a instalar.

```powershell
.\compilar.ps1
.\tools\testar.ps1
```

Deixe o projeto num caminho curto: os testes gravam arquivos de nome comprido e o Windows para em 260 caracteres. A pasta [`docs`](docs) explica a arquitetura, cada widget e as lições aprendidas.

[`tools/gravador-replay`](tools/gravador-replay) é um gravador à parte: com um replay passando, ele salva em CSV a posição e a velocidade de **todos** os carros, porque a memória compartilhada continua publicando.

## Bom saber

- Custo: todos os widgets juntos usam cerca de 10% de um núcleo num Ryzen 5 5600G em 2560 × 1440. A primeira versão usava 27%.
- Só lê a memória compartilhada. Não escreve no jogo nem muda os arquivos dele.
- Não acessa a internet. O servidor do OBS responde só neste PC.
- A pista vista de cima, na análise de voltas, foi testada com voltas simuladas. As bordas são aproximadas, estimadas por onde as voltas passaram.

## Licença

[MIT](LICENSE). Projeto da comunidade, sem vínculo com a Reiza Studios. Automobilista 2 e suas marcas pertencem aos respectivos donos.
