# AMS2 Overlay: manual de uso

[English](README.md)

Mostra a telemetria na tela enquanto você corre no Automobilista 2 e compara suas voltas depois da sessão. Funciona no Windows 10 e 11, sem instalação.

[Baixar](#baixar) · [Primeiro uso](#primeiro-uso) · [Arrumar os widgets](#arrumar-os-widgets) · [Atalhos](#atalhos) · [Widgets](#widgets) · [Painel de páginas](#painel-de-páginas) · [Análise de voltas](#análise-de-voltas) · [Configurações](#configurações) · [Problemas comuns](#problemas-comuns)

## Baixar

Baixe o **`AMS2Overlay.exe`** em [Releases](https://github.com/GabrielForchesatto/ams2-overlay/releases/latest) e coloque numa pasta só dele. As configurações e as voltas gravadas ficam nessa mesma pasta.

O .exe não é assinado, então o Windows pode avisar na primeira vez: clique em **Mais informações › Executar assim mesmo**.

## Primeiro uso

No AMS2, uma vez só:

1. **Opções › Sistema › Memória compartilhada = Project CARS 2**.
2. **Opções › Vídeo › Modo de exibição = Janela sem bordas**. Em tela cheia nenhum overlay aparece.

Depois:

1. Abra o `AMS2Overlay.exe`.
2. Abra o jogo e entre na pista. O overlay conecta sozinho.

![Página Início do painel](docs/img/painel-inicio.png)

Para ficar só com os widgets na tela, **minimize** o painel. Para voltar a ele, dê dois cliques no ícone do overlay ao lado do relógio do Windows. Fechar a janela do painel fecha o overlay.

## Arrumar os widgets

1. Aperte **Ctrl+Q** para destravar ou, no painel, clique em **Arrumar widgets na tela**.
2. Arraste cada widget para o lugar. O canto muda o tamanho. No Relativo, na Classificação e nos Pedais, a borda direita muda a largura. A de baixo muda a altura dos Pedais e o número de carros do Relativo.
3. Aperte **Ctrl+Q** de novo para travar. Com os widgets travados, o clique do mouse passa para o jogo.

Na página **Layout na tela** você também pode arrastar os widgets num desenho dos seus monitores.

Na página **Widgets** você liga e desliga cada um, muda o tamanho e escolhe se ele aparece em treino, classificação ou corrida. **Restaurar este widget** volta ao padrão.

![Página Widgets do painel](docs/img/painel-widgets.png)

## Atalhos

| Ação | Padrão |
|---|---|
| Travar ou destravar os widgets | Ctrl+Q |
| Mostrar ou ocultar todos os widgets | Ctrl+W |
| Restaurar: mostrar todos os widgets ligados e trazer de volta os que saíram da tela | Ctrl+T |
| Abrir o painel | sem tecla |
| Painel de páginas: trocar de página | direcional do volante, esquerda e direita |
| Painel de páginas: mudar o item da página | direcional do volante, cima e baixo |

Para trocar um atalho, abra **Teclas de atalho**, clique na caixa e aperte a tecla, a combinação ou o botão do volante. Esc cancela.

- Os atalhos de teclado valem só com o AMS2 na frente. Dá para mudar isso na mesma página.
- A tecla também chega ao jogo, então evite uma que o AMS2 já use.

## Widgets

![Widgets: classificação, relativo, delta, painel de páginas, pneus, combustível, painel, pedais, danos e bandeira](docs/img/widgets-pilotagem.png)

| Widget | O que mostra |
|---|---|
| **Relativo** | Carros à frente e atrás na pista, com a diferença em segundos |
| **Classificação** | Posição, punição atual, diferença, última volta e melhor volta de cada piloto |
| **Delta e tempos** | Diferença para a sua melhor volta, previsão da volta, setores e volta ideal (soma dos melhores setores) |
| **Combustível** | Quantas voltas o tanque dá, consumo por volta e litros que sobram ou faltam até o fim |
| **Pneus** | Temperatura (azul é frio, verde é o ideal, amarelo e vermelho são quente), pressão e desgaste (barrinha) de cada pneu |
| **Pedais** | Histórico do acelerador e do freio. O freio fica amarelo enquanto o ABS atua |
| **Painel** | Marcha, velocidade, giro, luz de troca, ABS, TC e balanço de freio |
| **Sessão** | Sessão, posição, volta ou tempo restante e relógio |
| **Painel de páginas** | Seis páginas no mesmo espaço, trocadas pelo volante |
| **Punições** | Sua punição e o que fazer. Aparece só quando há algo |
| **Bandeira** | Aparece só quando há bandeira |
| **Motor e danos** | Aparece só com temperatura alta ou dano |

**Etiquetas de punição na Classificação**

| Etiqueta | Significado |
|---|---|
| `DT` | Drive-through |
| `SG` | Stop & go |
| `ADV` | Advertência |
| `DSQ` | Desclassificado |

**Cores dos setores no Delta:** roxo é o melhor setor da sessão entre todos os carros, verde é o seu melhor e amarelo é mais lento que o seu melhor.

## Painel de páginas

Use esquerda e direita no direcional do volante para trocar de página: Relativo, Tempos, Pneus, Combustível, Pista e Estratégia.

Cima e baixo funcionam em duas páginas:

- **Tempos:** alterna entre as diferenças e os tempos dos setores.
- **Estratégia:** muda a meta de economia, de 0 a 5 voltas a mais com o mesmo tanque. A página mostra quanto gastar por volta para chegar nela.

Em **Widgets › Painel de páginas** você escolhe quais páginas aparecem e qual abre primeiro.

## Análise de voltas

O overlay grava suas voltas enquanto você corre. Para ver, clique em **Análise de voltas** na página Início. Ela abre no navegador.

1. Escolha a **pista**, o **carro** e a **sessão**.
2. Em **Volta**, escolha a volta que quer analisar (azul). Em **Comparar com**, escolha a referência (branco), como a que está marcada com "a melhor".
3. Leia a frase do topo: ela diz em que curva ficou a maior perda ou o maior ganho e por quê.
4. Clique numa curva, na pista ou na tabela, para ver só ela. Aperte o play para ver os dois carros andando.

![Análise de voltas em Interlagos, volta 2 contra a melhor](docs/img/analise-de-voltas.png)

- **Pista:** laranja é onde você perdeu tempo e verde é onde ganhou. As bordas são aproximadas.
- **Ao longo da volta:** diferença, velocidade, freio, acelerador, volante e marcha.
- **Curva a curva:** tempo perdido ou ganho, velocidade mínima e onde você freou em cada volta.

Só entram voltas completas: a primeira volta da corrida e as de entrada e saída do box ficam de fora. Os arquivos ficam na pasta `voltas`, ao lado do programa, até você apagar.

## Configurações

Na página **Geral**:

- **Tamanho, opacidade e atualizações por segundo** de todos os widgets.
- **Esconder os widgets** no menu, com o jogo pausado ou quando o AMS2 não está na frente.
- **Iniciar com o Windows**.
- **Exportar e importar configurações:** salva posições, opções, atalhos e melhores voltas num arquivo, para backup ou para levar a outro PC.

## Problemas comuns

| Problema | O que fazer |
|---|---|
| Nenhum widget aparece | Entre na pista: no menu e com o jogo pausado eles ficam escondidos. Confira se o jogo está em **Janela sem bordas** e aperte Ctrl+T |
| O painel continua em "Aguardando o AMS2" | Confira **Memória compartilhada = Project CARS 2** e reinicie o jogo |
| Um widget sumiu | Veja se ele está ligado em **Widgets** e marcado para a sessão atual. Punições, Bandeira e Motor e danos só aparecem quando há algo a mostrar |
| O widget não se move com o mouse | Ele está travado. Aperte Ctrl+Q |
| O atalho não funciona | Veja o aviso ao lado dele em **Teclas de atalho** e confira se o AMS2 está na frente |
| A Análise de voltas está vazia | Complete pelo menos uma volta inteira, sem passar pelo box |
