# Arquitetura

## Visão geral
```
 AMS2 ──memória "$pcars2$"──► SharedMemoryReader ──► SharedMemory (d)
                                       │                   │
 DemoSource (sem jogo) ────────────────┘                   ▼
                                                     Tracker (gaps, delta, consumo, setores)
                                                           │
                       ┌───────────────────────────────────┼─────────────────────────────┐
                       ▼                                   ▼                             ▼
            Painter.Tick / Paint                BroadcastState.Update ──► BModel   ServerWeatherClient (API do
            (widgets de pilotagem)                     │          │               servidor dedicado) ──► ctx.Wx
                       │                               │          └─► BroadcastServer (HTTP/SSE :8790) ──► OBS
                       ▼                               ▼
            OverlayWindow.Render ◄──────────── TvPainter (gráficos de TV na tela)
            (FrameSurface → UpdateLayeredWindow)
```
Tudo roda numa thread só, a da interface (WinForms). As exceções são o cliente do clima e o servidor HTTP, que têm threads próprias.

## O laço: `App.Tick` (`src\Aplicativo\App.cs`)
Um `System.Windows.Forms.Timer` chama `Tick` a cada quadro (`geral.fps`, padrão 30). A cada chamada:
1. **Pedido de painel**: atende se outra cópia do exe pediu (EventWaitHandle `AMS2Overlay_Livre_painel`).
2. **Demonstração da TV**: câmera trocando de carro; resultado na tela de 40 a 52 s de cada minuto.
3. **Dados**:
   - em modo demo: `demo.Step(dt)`;
   - senão: `reader.Read()`, depois `RememberTrack` (1 vez por segundo) e o pedido de clima ao servidor.
4. **Tracker**: `ctx.T.Update(d, acc, fresh)`, só quando chegou dado novo.
5. **Transmissão**: `bstate.Update(...)` cerca de 10 vezes por segundo, se há modo TV ou página do OBS aberta. Gera `ctx.B` e o JSON do servidor.
6. **Migrações únicas**: `MigrateBase` (escala pelo monitor, v1.14) e `MigrateV2` (visual 2.0).
7. **Cada janela**:
   - `w.P.Tick(ctx)` (histórico: traço dos pedais, batalha...);
   - decide se aparece: modo, `ativo`, sessão (`sessao_*`), `HasContent`, travado ou destravado, fora da pista;
   - `w.Due(ctx)` limita a taxa ao `Hz` do widget; então `w.Render(ctx)`.
8. **Aviso rápido (toast)** dos atalhos.
9. **"Sempre no topo"**: reafirmado só quando muda a janela em primeiro plano (ou a cada 15 s).
10. **A cada 2 s**: mede o custo (CPU e envios) e atualiza o texto da bandeja.

## Desenho de um widget
- `Painter` (`src\Widgets\Painter.cs`):
  - `Measure(ctx)` → tamanho lógico;
  - `Paint(g, ctx)` → desenha em coordenadas lógicas;
  - `HasContent(ctx)` → falso esconde o widget quando travado (ex.: bandeira sem bandeira);
  - `Tick(ctx)` → guarda histórico;
  - `Hz` → taxa máxima.
- `OverlayWindow` (`src\Visual\OverlayWindow.cs`):
  - uma janela por camadas (layered window), sem borda, por widget;
  - **escala** = `BaseScale` (altura do monitor / 1080, `geral.escala_base=auto`) × `geral.escala` × `<widget>.escala`;
  - desenha num `FrameSurface` (DIB 32 bits) e envia com `UpdateLayeredWindow`;
  - só reenvia se a imagem mudou (contador `Sent`);
  - **travada**, o clique atravessa para o jogo; **destravada**, mostra uma faixa de edição, arrasta e redimensiona (alça de 16 px e roda do mouse).
- `Theme` (`src\Visual\Theme.cs`): cores, fontes (Bahnschrift), formas (`Panel`, `Round`, `Chip`...) e um **cache de desenho** (sprites de texto e formas). Ele é a maior economia de CPU; `--sem-cache` desliga, só para comparar.
- `Draw(painter, ctx, escala)` (estático em `OverlayWindow`) desenha num Bitmap sem janela. Os snapshots, a prévia do painel e os testes usam esse caminho.

## Transmissão (TV)
- `BroadcastState` (`src\Transmissao\BroadcastState.cs`) transforma `d` + `Tracker` num `BModel`. O modelo tem:
  - carros com posição, gap, intervalo, box e ultrapassagens;
  - foco da câmera e batalha;
  - eventos (volta rápida, box, ultrapassagem, abandono, bandeira);
  - estilo: título, cor, partes da barra.
- Os `TvPainter` (`src\Widgets\Transmissao\`) desenham o `BModel` na tela (modo transmissão).
- O `BroadcastServer` serve `transmissao\*.html` e o estado em JSON/SSE para o OBS. As páginas vão também dentro do exe (`compilar.ps1`), que funciona sozinho; se a pasta existir ao lado dele, ela vale mais. **O mesmo modelo** alimenta a tela e o OBS: toda opção nova de TV precisa ir para os dois lados (`BroadcastState.ToJson` + `transmissao.js`).
- `TrackMap` aprende o traçado pelas posições dos carros e o salva em `mapas\<local>_<variação>_<comprimento>.txt`. Quem usa é a corrida de exemplo da prévia do painel (`DemoTrack`), que só lê. O widget que desenhava o mapa saiu na v5.9.2.

## Análise de voltas (v5.6)
- `App.Tick` chama `LapRecorder.Update(d, now)` a cada dado novo (nunca na demo). A volta é aberta e fechada na linha de chegada, quando a distância **e** o relógio da volta recomeçam (podem vir com um quadro de diferença).
- Um arquivo `.jsonl` por sessão em `voltas\`. `LapStore` lê para o `BroadcastServer`: `/api/voltas` (lista, sem os pontos, com cache) e `/api/voltas/ID`.
- `transmissao\analise.html` faz toda a conta no navegador: curvas, freadas, diferença. A pista é desenhada com x para a direita e z para cima.
- Freio, acelerador e volante são os do carro em foco na câmera (`mBrake`, `mThrottle`, `mSteering`).

## Painel (launcher)
- `PanelForm` (`src\Painel\`): uma parte por página (`PanelForm.Inicio.cs`, `.Widgets.cs`, `.Layout.cs`, `.Atalhos.cs`, `.Transmissao.cs`, `.Geral.cs`).
  - O X fecha o overlay, com a pergunta do "Sair do overlay" (v5.6; antes só minimizava). Minimizar deixa só os widgets.
  - `RefreshLive` atualiza a cada 500 ms com o painel visível.
  - `Changed()` = `cfg.Save()` + `app.Refresh()`.
- **Opções de widget**: tabela `Options` em `PanelForm.Widgets.cs` (tipos `I`, `F`, `B`, `C`, `T`; `Sec` para gravar em outra seção). Opção nova = uma linha nessa tabela + a leitura no painter.
- `PreviewSample`: corrida de exemplo própria do painel, separada dos widgets da tela.
  - Aquece 131 s de corrida (~0,15 s).
  - Força uma situação de exemplo para os widgets condicionais (bandeira, alerta, eventos, resultado).
  - Anda a cada 150 ms só com a página Widgets visível.
- `Controles.cs`: controles desenhados (`Lz` = tokens do launcher, `Toggle`, `PillButton`, `NavItem`, `WidgetList`, `WidgetPreview`...).

## Atalhos
- `RegisterHotKey` funciona fora do jogo. **Com o AMS2 na frente, o DirectInput dele bloqueia**. Por isso `KeyPoller` lê o teclado com `GetAsyncKeyState` enquanto o jogo está em primeiro plano; `HotkeyDedupe` evita disparar duas vezes.
- `atalhos.log`, ao lado do exe, registra cada atalho recebido. Use para diagnosticar.

## Arquivos ao lado do exe
`overlay.ini` (configuração), `atalhos.log`, `mapas\`, `melhores-voltas\` (delta por pista e carro), `voltas\` (voltas gravadas para a Análise, v5.6), `transmissao\`, `versoes\` (zips e exes antigos), `testes\saida\` (saída dos testes, pode apagar).
