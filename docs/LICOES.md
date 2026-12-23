# Lições e armadilhas

Coisas que já custaram tempo. Leia antes de mexer na área.

## Jogo e memória
- **AMS2 bloqueia `RegisterHotKey`** com ele na frente (DirectInput). Solução: `KeyPoller` com `GetAsyncKeyState` só com o jogo em primeiro plano. Prova: `atalhos.log`. O mesmo vale para Print Screen e ShareX.
- **Formato da memória**: o jogo pode estar publicando em "Project CARS 1" (`$pcars$`). O overlay detecta (`reader.WrongFormat`) e avisa; a correção é no jogo: Opções > Sistema > Memória compartilhada = Project CARS 2.
- **Vento vem em m/s** (mostrado em km/h). A direção da seta no jogo ainda não foi conferida (existe a opção `inverter_vento`).
- **A previsão do tempo não sai do jogo** no lobby normal; só a API do servidor dedicado tem (widget de clima, `detalhes`).
- **O jogo precisa estar em janela sem bordas**: em tela cheia exclusiva nenhum overlay aparece. A captura do Game Bar não pega o overlay (use OBS ou captura de tela inteira).
- **Os campos "do jogador" seguem a câmera** (`mCarName` e companhia): nunca use esses campos para saber se a sessão mudou. Até a 5.2 a `SessionKey` tinha o `mCarName`, e trocar a câmera para outro modelo zerava a sessão inteira (setores, paradas, punições, grid). Sessão = pista + tipo de sessão; o carro fica na `Tracker.CarKey`.
- **Câmera**: dá para mudar a câmera do jogo por teclado. Só a seta não troca; seta + Enter troca (dito pelo autor, não implementado). Cliques sintéticos não chegam ao jogo com ele na frente.

- **Pista e eixo z**: a pista se desenha com x para a direita e z **para cima** (`maxZ - z`), como na Análise de voltas. Em 13/12 uma conferência leu o sentido das pistas com z para baixo e concluiu, errado, que o mapa da TV saía espelhado. Confira sempre por essa conta.

## Janelas e painel
- **Painel preto ao abrir pela barra de tarefas**: um `ShowWindow` cru não cria os controles. Use `ShowMinimizedQuiet` (opacidade 0 + `Show` sem ativar + `SW_SHOWMINNOACTIVE`).
- **Teste de janela sem incomodar**: DWM cloak (`DwmSetWindowAttribute` 13) + `PrintWindow(h, hdc, 2)`. Ver `PanelForm.TestShow` e `Bench.PanelTest`.
- **"Sempre no topo"** reafirmado só quando muda a janela da frente: fazer a cada 2 s em todas as janelas custava CPU.
- **Fontes comparadas por valor** (v2.4): `Font.Equals` diz que `M(14.5)` (números) e `S(14.5)` (texto) são iguais. O `Theme` marcava as fontes de números num `HashSet<Font>` comum, então o texto do mesmo tamanho era desenhado letra por letra ("Treino · Tarumã" com o T alto, "MELHOR VOLTA" torto), dependendo de quais widgets estavam ligados. Agora as coleções de fontes usam `SameFont` (referência). E palavra numa fonte de números vai sozinha para a fonte de texto (`Theme.Effective`). O `--auditoria-teste` acusa se voltar.
- **Texto dos widgets sem grid-fit** (v2.3): com `AntiAliasGridFit` a Bahnschrift em tamanho pequeno e escala fracionária (ex.: 1,13) sai com peso desigual ("G55 GT4" mais grosso que "Ginetta") e letras tortas; o autor viu como "quebrada e sem resolução". `Theme.Hint` = `AntiAlias` resolve sem custo a mais. Compare com `--texto-teste pasta`.
- **Layered windows**: só reenviar quando a imagem mudou. O `Hz` por widget e o cache do `Theme` levaram o custo de 27,4% para 6,6% de um núcleo (escala 1).

- **Mapa da pista** (v2.6; o widget saiu na v5.9.2): os mapas eram salvos aos 95% e nunca mais completados (todos ficaram com 571 de 600 pontos), e o desenho ligava os buracos com retas. Numa pista nova (Le Mans, 13,6 km) o traçado demora uma volta inteira dos carros para aparecer, e os carros fora do trecho aprendido saíam do quadro. O que resolveu: salvar de novo a cada 1% a mais (continua assim), desenhar só trechos contínuos, enquadrar também as posições dos carros enquanto aprendia e mostrar "Aprendendo a pista x%".
- **Volta de saída dos boxes conta como inválida** no jogo: no início de uma classificação todos apareciam com 1 inválida. O `PenaltyTracker` ignora a volta que passou pelos boxes.

## Demo e estado salvo
- **Demonstração da TV presa depois de reiniciar** (ficou em modo TV com dados falsos): agora a demo grava uma marca (`demo_tv` + o que estava antes) e `RecoverFromTvDemo` desfaz no início. Toda função que muda `modo`/`demo` temporariamente precisa de marca e desfazer.
- **A demo usa a pista real da etapa** (`mapas\` + `ultima_pista_*`) e o ritmo da melhor volta. Uma pista inventada com nome de pista real confundiu o autor ("pq ta usando dados mockados?").
- **Migração de layout**: ancorar cada widget sozinho na borda sobrepunha widgets; ancorar por terços quebrava grupos. O que funciona: grupos (`AnchorScaleAll`) e pilhas que mantêm o espaço (`ReflowV2`). Teste com o ini real dele (`--layout-teste`).

## Ferramentas
- **PowerShell 5.1 lê .ps1 sem BOM como ANSI**: acentos viram lixo e comparações falham em silêncio. Grave scripts com BOM.
- **Em PowerShell, `,` tem precedência sobre `+`**: `@('a', 'b' + "`r`n" + 'c')` vira um array com elementos a mais. Num script de troca de texto, isso trocou todas as quebras de linha de um arquivo (14/11; desfeito). Monte strings longas em variáveis antes de pôr no array.
- **`if (...) { @(...) }` atribuído a uma variável desenrola o array** (um elemento vira string). Use `$x = @(); if (...) { $x = @(...) }`.
- **Arquivos locais não abrem no navegador interno** com script; para testar as páginas do OBS, suba `--transmissao-teste` e abra `http://localhost:porta`.

## Scripts
- **Script que lê e regrava arquivo (23/11):** no PowerShell, `cd` não muda a pasta do .NET; `[IO.File]::ReadAllBytes('src\...')` relativo falhou, o texto ficou nulo e o `WriteAllText` gravou o `Tracker.cs` **vazio** (recuperado do zip de `versoes\teste`). Use caminho absoluto, pare se a leitura der 0 bytes ou o resultado for vazio, ou use a ferramenta Edit.
