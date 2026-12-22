# AMS2 Overlay

[English](README.md) · Parte de [Ideias de AMS2 para a Reiza](https://github.com/GabrielForchesatto/ams2-ideas-for-reiza/blob/main/README.pt-BR.md)

Telemetria na tela, gráficos de TV e análise de voltas para o Automobilista 2, lidos da memória compartilhada do próprio jogo. Um programa pequeno para Windows, sem instalação.

## Como começou

O carro da frente é mais lento do que eu, ou só parece por causa do vácuo? Ele tem punição para cumprir? O meu combustível chega? No meio de uma corrida, quase toda decisão depende de alguma coisa que eu não conseguia ver. Comecei o overlay em novembro para ter essas respostas sem tirar o olho da pista.

Poucos dias depois, os mesmos dados ganharam um segundo uso. O meu grupo transmite as corridas, e só a imagem do jogo não conta a quem assiste quem está brigando pelo quê. Desenhei tudo de novo para esse público: torre, batalha, punições e um aviso para quem escolhe a câmera quando alguém está numa volta boa.

Aí veio a pergunta do dia seguinte: onde foi que eu perdi tempo? Os widgets mostram o momento e seguem em frente. Então o overlay passou a gravar cada volta, e uma página compara duas delas curva a curva. Ela começa por uma frase, porque ler gráfico de telemetria exige prática.

Tudo sai da memória compartilhada que o jogo já publica, e nenhum arquivo do jogo é alterado. O que ele não entrega, como a diferença para cada carro, eu calculo pela hora em que cada um passa por pontos a cada dez metros. A primeira versão gastava 27% de um núcleo do processador. Redesenhar só o que mudou baixou para uns 10%.

## O que ele faz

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

## As telas, uma a uma

Todos os pilotos e voltas daqui são inventados.

### Pilotando

Cada quadro é um widget separado: você escolhe quais mostrar e onde. Na classificação, as etiquetas laranja são punições pendentes (`DT` é drive-through, `SG` é stop & go). No delta, a última linha é a volta ideal. No combustível, "sobra 10.9 L" é o que vai sobrar no fim da corrida.

![Widgets de pilotagem: classificação, relativo, delta, painel de páginas, pneus, combustível, painel, pedais, danos e bandeira](docs/img/widgets-pilotagem.png)

### Na transmissão

Os mesmos dados, desenhados para quem assiste, na tela ou no OBS. Classificação e torre ocupam a lateral; o piloto em foco segue a câmera; o aviso de volta melhor diz a quem dirige a transmissão quem mostrar; batalha, punições e eventos aparecem quando há o que mostrar.

![Widgets de TV: classificação, torre, piloto em foco, volta melhor, batalha, punições, eventos, mapa e sessão](docs/img/widgets-transmissao.png)

### Depois da corrida: análise de voltas

Duas voltas lado a lado: a escolhida (azul) e a melhor (branco). Leia de cima para baixo:

1. **A frase** diz onde se perdeu mais tempo: aqui, na curva 7, 0,21 s, por frear 7 m antes.
2. **A pista** mostra em laranja onde se perdeu tempo, com os dois carros no mesmo instante da volta.
3. **Os gráficos** mostram diferença, velocidade, freio, acelerador, volante e marcha.
4. **A tabela** mostra cada curva: tempo perdido, velocidade mínima e onde você freou em cada volta.

![Análise de voltas em Interlagos, volta 2 contra a melhor](docs/img/analise-de-voltas.png)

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
