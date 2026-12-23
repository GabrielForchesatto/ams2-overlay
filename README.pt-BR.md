# AMS2 Overlay

[English](README.md) · Parte de [Ideias de AMS2 para a Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza/blob/main/README.pt-BR.md)

Telemetria na tela, gráficos de TV e análise de voltas para o Automobilista 2, lidos da memória compartilhada do próprio jogo. Um programa pequeno para Windows, sem instalação.

## O que resolve

Reúne na tela as informações usadas para decidir ritmo, estratégia e ultrapassagens. Os mesmos dados alimentam os gráficos de transmissão e a análise de voltas depois da sessão.

## Recursos

| Recurso | Descrição |
|---|---|
| **Relativo** | Carros à frente e atrás na pista, com a diferença em segundos |
| **Classificação** | Diferença, última volta, melhor volta e punição atual de cada piloto (DT, SG, advertência, DSQ) |
| **Delta** | Diferença para a melhor volta, previsão da volta e volta ideal (soma dos melhores setores) |
| **Combustível** | Consumo por volta, voltas restantes e litros que sobram ou faltam até o fim. A estimativa começa na primeira volta, e o consumo fica salvo por pista e carro |
| **Pedais** | Histórico de freio, acelerador e embreagem. A linha do freio fica amarela enquanto o ABS atua |
| **Painel** | Marcha, velocidade, giro, luz de troca, balanço de freio e nível de ABS e TC |
| **Painel de páginas** | Relativo, tempos, pneus, combustível, pista e estratégia no mesmo espaço, trocados pelo direcional do volante |
| **Punições** | Drive-through, stop & go, advertências e voltas inválidas. A punição pendente fica na tela até ser cumprida |
| **Gráficos de TV** | Torre, piloto em foco com setores ao vivo, batalha, eventos, punições e barra da sessão, na tela ou em páginas para o OBS |
| **Aviso de volta melhor** | Na classificação, indica o piloto que entra no setor 3 à frente da própria melhor volta |
| **Análise de voltas** | Duas voltas comparadas curva a curva: tempo perdido, ponto de freada, velocidade mínima, pedais, volante e marcha |

## Telas

Todos os pilotos e voltas daqui são inventados.

### Pilotando

Cada quadro é um widget separado: você escolhe quais mostrar e onde. Na classificação, as etiquetas laranja são punições pendentes (`DT` é drive-through, `SG` é stop & go). No delta, a última linha é a volta ideal. No combustível, "sobra 10.9 L" é o que vai sobrar no fim da corrida.

![Widgets de pilotagem: classificação, relativo, delta, painel de páginas, pneus, combustível, painel, pedais, danos e bandeira](docs/img/widgets-pilotagem.png)

### Na transmissão

Os mesmos dados em gráficos para quem assiste, na tela ou no OBS. Classificação e torre ocupam a lateral. O piloto em foco segue a câmera. O aviso de volta melhor, a batalha, as punições e os eventos aparecem só quando há o que mostrar.

![Widgets de TV: classificação, torre, piloto em foco, volta melhor, batalha, punições, eventos e sessão](docs/img/widgets-transmissao.png)

### Depois da corrida: análise de voltas

Compara a volta escolhida (azul) com a melhor (branco):

1. **A frase** diz onde se perdeu mais tempo: aqui, na curva 7, 0,21 s, por frear 7 m antes.
2. **A pista** mostra em laranja onde se perdeu tempo, com os dois carros no mesmo instante da volta.
3. **Os gráficos** mostram diferença, velocidade, freio, acelerador, volante e marcha.
4. **A tabela** mostra cada curva: tempo perdido, velocidade mínima e onde você freou em cada volta.

![Análise de voltas em Interlagos, volta 2 contra a melhor](docs/img/analise-de-voltas.png)

## Sugestões para o jogo base

1. Coluna de punição na classificação e aviso fixo enquanto houver punição pendente.
2. Relativo, volta ideal e combustível até o fim como elementos nativos do HUD.
3. Modo de transmissão na visão de espectador: torre, batalha, piloto em foco com setores.
4. Comparação de voltas depois da sessão. O jogo já tem os dados; aqui cada volta ocupa 32 KB.
5. Na memória compartilhada: previsão do tempo, diferença para cada carro, bordas da pista, pneus dos outros carros, punições em segundos e avisos de limite de pista. Hoje nada disso é publicado.
6. Atalhos globais: com o jogo na frente, os atalhos do Windows param de funcionar, inclusive o Print Screen e o `RegisterHotKey`. O overlay precisa ler o teclado diretamente.

## Baixar

Em [Releases](https://github.com/GabrielForchesatto/ams2-overlay/releases/latest):

- `AMS2Overlay.exe`: o programa completo num arquivo só, sem nada para extrair. É o recomendado.
- `AMS2Overlay-5.9.2.zip`: o mesmo programa com 31 traçados de pista para a prévia dos widgets no painel, um arquivo de voltas de exemplo e as páginas do OBS para quem quiser editá-las.
- `Source code (zip)`: o projeto inteiro.

Windows 10 ou 11. O .exe não é assinado, então o SmartScreen pode avisar na primeira vez: **Mais informações › Executar assim mesmo**.

## Primeiro uso

1. No AMS2: **Opções › Sistema › Memória compartilhada = Project CARS 2**.
2. No AMS2: **Opções › Vídeo › Modo de exibição = Janela sem bordas** (em tela cheia nenhum overlay aparece).
3. Abra o `AMS2Overlay.exe`, destrave os widgets (Ctrl+Q), arraste para o lugar e trave de novo.
4. **Apenas para quem faz live stream**: no OBS, crie uma fonte de navegador com `http://localhost:8790/transmissao/index.html`, que lista todas as páginas.

## Amostras

- [`amostras/voltas`](amostras/voltas): voltas simuladas em Interlagos. Copie o arquivo para uma pasta `voltas` ao lado do .exe e abra **Análise de voltas** no Início.
- [`transmissao/pilotos.exemplo.csv`](transmissao/pilotos.exemplo.csv): nomes, siglas, números e cores para a transmissão de uma liga.
- [`mapas`](mapas): 31 traçados aprendidos pelas posições dos carros. A prévia dos widgets no painel usa o da última pista jogada.

## Compilar e testar

Usa o compilador C# que já vem no Windows (.NET Framework 4). Nada a instalar.

```powershell
.\compilar.ps1
.\tools\testar.ps1
```

Deixe o projeto num caminho curto: os testes gravam arquivos de nome comprido e o Windows para em 260 caracteres. A pasta [`docs`](docs) explica a arquitetura, cada widget e as lições aprendidas.

[`tools/gravador-replay`](tools/gravador-replay) é um gravador à parte: com um replay passando, ele salva em CSV a posição e a velocidade de **todos** os carros, porque a memória compartilhada continua publicando.

## Bom saber

- Custo: todos os widgets juntos usam cerca de 10% de um núcleo do processador num Ryzen 5 5600G em 2560 × 1440.
- Só lê a memória compartilhada.
- Não acessa a internet. O servidor do OBS responde só neste PC.
- A pista vista de cima, na análise de voltas, foi testada com voltas simuladas. As bordas são aproximadas, estimadas por onde as voltas passaram.

## Licença

[MIT](LICENSE). Projeto da comunidade, sem vínculo com a Reiza Studios. Automobilista 2 e suas marcas pertencem aos respectivos donos.
