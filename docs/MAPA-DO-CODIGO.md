# Mapa do código

> Gerado por `tools\mapa.ps1` em 2026-12-30 18:41. Não edite à mão: rode o script de novo.

## Analise

**AnalysisServer.cs** (122 linhas)
- `AnalysisServer` (linha 16) — Servidor HTTP mínimo da Análise de voltas, só no próprio PC (127.0.0.1 e ::1). Sobe quando a análise é aberta. /analise.html a página, que vai dentro do exe (compilar.ps1) /api/voltas sessões gravadas (LapRecorder); /...
  - métodos: AnalysisServer:29, Start:31, Accept:39, OnAccept:44, ReadLine:54, Handle:67, PageHtml:98, Reply:104, Dispose:114

**Json.cs** (41 linhas)
- `J` (linha 14) — Ajuda para montar JSON sem biblioteca.
  - métodos: Q:16, F:38, B:39

## Aplicativo

**App.Atalhos.cs** (213 linhas)
- `App` (linha 17)
  - métodos: Toast:20, KeyText:29, ApplyHotkeys:43, IsGameWindow:91, UpdateGameKeys:117, SuspendHotkeys:137, UpdateShortcutLabels:140, Label:149, OnHotkey:158, ToastFor:172, LogHotkey:195

**App.Bandeja.cs** (173 linhas)
- `App` (linha 17)
  - métodos: ShowPanel:19, GameRunning:38, OpenAnalysis:57, LaunchGame:72, BuildTray:78, Choice:134, StartupEnabled:158, ToggleStartup:162

**App.cs** (363 linhas)
- `App` (linha 17)
  - métodos: GameInFront:45, SessionKey:67, App:78, SetShowAll:186, SetFps:188, Refresh:195, StatusText:210, SetLocked:221, ReloadConfig:231, Tick:241, Quit:346

**App.Demo.cs** (87 linhas)
- `App` (linha 17)
  - métodos: StageTrack:23, RememberTrack:43, SetDemo:77

**App.Layout.cs** (260 linhas)
- `App` (linha 17)
  - métodos: AnchorScale:27, Anchor:34, AnchorScaleAll:46, ReflowV2:83, MigrateV2:122, MigrateBase:147, RestoreView:194, OnAnyScreen:212, ResetPositions:222, ResetPosition:228, MoveWidget:235, WidgetSize:243

**BroadcastCleanup.cs** (38 linhas)
- `BroadcastCleanup` (linha 10) — v7.0: tira do overlay.ini o que era dos gráficos de transmissão (saíram do overlay), sem mexer nos widgets do piloto. Vale também para um .ams2cfg exportado por uma versão antiga. A porta da Análise de voltas morava e...
  - métodos: Old:15, Needed:21, Run:29

**Config.cs** (117 linhas)
- `Config` (linha 13) — Arquivo overlay.ini simples: [secao] chave=valor.
  - métodos: Config:20, Load:22, Save:38, Set:55, Set:65, Set:66, Set:67, RemoveSection:70, RemoveKey:78, Sections:85, Has:87, Get:93, GetF:100, GetI:106, GetB:111

**ConfigTransfer.cs** (246 linhas)
- `ConfigTransfer` (linha 19) — v3.4: as configurações do usuário sobrevivem à atualização. - Cada abertura anota a pasta do programa em HKCU\Software\AMS2Overlay ("pasta"). - Aberto numa pasta sem overlay.ini (versão nova extraída em outro lugar), ...
  - métodos: Norm:28, LastFolder:30, Remember:37, ImportFromPrevious:52, RunKeyExe:58, DefaultFolders:75, FindPrevious:86, ImportFromPrevious:123, CopyMissing:140, CopyFileIfMissing:149, WithoutOldKeys:158, Export:172, AddText:192, Import:205

**Ctx.cs** (23 linhas)
- `Ctx` (linha 13) — Tudo o que um widget precisa para desenhar um quadro.

**Program.cs** (189 linhas)
- `Program` (linha 17)
  - métodos: Sync:33, Main:38, CloseOtherChannel:102, HoldChannel:116, CloseOtherTest:129, AllPainters:141, AllPaintersRaw:143, Logo:151, WriteIcon:168

## Atalhos

**HotkeyBox.cs** (131 linhas)
- `HotkeyBox` (linha 15) — Caixa que grava um atalho: clique, aperte a tecla ou combinação e pronto. Grava exatamente o que foi apertado (8, Num 9, Ctrl + 9, Alt + F2...). Esc cancela.
  - métodos: HotkeyBox:24, JoyTick:41, Start:51, Cancel:66, OnMouseDown:73, OnLostFocus:74, IsInputKey:75, ProcessCmdKey:80, ProcessDialogKey:86, WndProc:88, Record:104, OnPaint:116

**HotkeyDedupe.cs** (32 linhas)
- `HotkeyDedupe` (linha 15) — Com o AMS2 na frente, o mesmo aperto pode chegar duas vezes: pelo registro do Windows (se o jogo deixar passar) e pela leitura direta. Vale o primeiro; o da outra origem é ignorado se a hora do aperto ficar a menos de...
  - métodos: Accept:20

**Hotkeys.cs** (182 linhas)
- `Hotkeys` (linha 18) — Ações com tecla de atalho e o texto que vai no overlay.ini ([atalhos]). Formato guardado: "8", "NumPad9", "Ctrl+9", "Ctrl+Alt+L", "Shift+F5", "Nenhum". v4.4: todo atalho de teclado vale só com o AMS2 em primeiro plano...
  - métodos: Get:42, Everywhere:45, IsGlobal:48, ModsFrom:50, IsModifierKey:55, Parse:62, KeyFromToken:92, Format:109, Display:118, DisplayMods:127, KeyName:135

**HotkeyWindow.cs** (62 linhas)
- `HotkeyWindow` (linha 15) — Recebe as teclas de atalho globais (RegisterHotKey) e os apertos lidos direto do teclado pelo KeyPoller. Pressed(id, veio da leitura direta?, hora do aperto em ms do relógio do Windows).
  - métodos: HotkeyWindow:23, Register:25, Unregister:33, UnregisterAll:40, WndProc:46, Dispose:56

**JoyInput.cs** (109 linhas)
- `JoyInput` (linha 12) — v4.0: botões e d-pad do volante (ou controle) como atalho. Só leitura, pelo winmm (joyGetPosEx): não toma o dispositivo do jogo e o botão continua chegando ao AMS2. Limite do winmm: 16 dispositivos, 32 botões e 1 d-pa...
  - métodos: Read:29, Down:43, Parse:54, Format:72, Display:78, FirstPressed:90

**KeyPoller.cs** (124 linhas)
- `KeyPoller` (linha 18) — Lê o teclado direto (GetAsyncKeyState, o mesmo método do OBS) enquanto o AMS2 está em primeiro plano. Motivo: o AMS2 lê o teclado pelo DirectInput e, com ele na frente, o Windows não entrega a nenhum programa os atalh...
  - métodos: KeyPoller:47, SetBinds:55, ModsNow:69, Step:76, JoyDown:101, Loop:112, Dispose:122

## Clima

**WeatherNames.cs** (96 linhas)
- `WeatherNames` (linha 14) — Nomes dos climas do AMS2 em português e cor de cada tipo.
  - métodos: Pt:40, KindColor:53, RainClass:71, WetClass:76, LeaderLaps:80

## Demo

**DemoSource.cs** (296 linhas)
- `DemoSource` (linha 11) — Gera uma corrida falsa para testar e posicionar os widgets sem o jogo aberto.
  - métodos: Pace:30, DemoSource:40, DemoSource:43, SpeedFactor:104, Step:111, Clamp:287, TrackXZ:289

**DemoTrack.cs** (124 linhas)
- `DemoTrack` (linha 14) — Pista real para a demonstração: local e traçado como o jogo publica, comprimento e o traçado aprendido (mapas\, 600 pontos x;z ao longo da volta). Calcula também a velocidade ao longo da volta pela curvatura do traçado.
  - métodos: Load:25, BuildSpeed:68, Index:102, At:111, Speed:118

## Jogo

**LapRecorder.cs** (345 linhas)
- `LapRecorder` (linha 18) — v5.6: grava cada volta inteira do carro em foco para a Análise de voltas (analise\analise.html). Um ponto a cada ~5 m de pista: tempo, velocidade, freio, acelerador, volante, marcha e posição no mundo. - Só entra volt...
  - métodos: LapRecorder:54, Update:56, Flush:108, Remember:110, Drop:111, NewSession:113, Open:126, AtLine:135, Fill:143, Close:153, Finish:166, Save:176, Write:199
- `LapStore` (linha 226) — v5.6: lê as voltas gravadas para a página de análise (/api/voltas e /api/voltas/sessão).
  - métodos: LoadIndex:236, SaveIndex:254, Forget:268, Lines:270, List:281, Summary:304, Session:329

**PenaltyTracker.cs** (82 linhas)
- `PenaltyTracker` (linha 12) — Punições de todos os pilotos na sessão (v2.4). O jogo só publica o estado de agora: drive-through ou stop &amp; go pendente (mPitSchedule / mPitSchedules), bandeira preta e branca (advertência), preta (desclassificado...
  - métodos: Get:32, Update:38

**SharedMemory.cs** (329 linhas)
- `SM` (linha 9)
  - métodos: Str:46, Str:54, SetStr:56
- `ParticipantInfo` (linha 65)
- `SharedMemory` (linha 78)
  - métodos: CreateEmpty:261, Name:276, CarName:277, CarClass:278, Compound:279, Track:280, TrackParts:287, TrackName:299

**SharedMemoryReader.cs** (109 linhas)
- `SharedMemoryReader` (linha 11) — Lê a memória compartilhada "$pcars2$" do AMS2 de forma consistente (número de sequência).
  - métodos: SharedMemoryReader:39, Open:41, Close:62, Read:71, Dispose:103

**Tracker.cs** (411 linhas)
- `Tracker` (linha 11) — Dados derivados: gaps reais por pontos de passagem, delta para a melhor volta, consumo.
  - métodos: Tracker:51, Reset:60, CarKeyOf:76, ResetCar:79, NewProfile:91, Update:98, UpdatePlayer:149, Push:223, AvgFuel:225, FuelEstimate:234, FuelFile:248, FuelKey:249, LoadFuel:251, SaveFuel:269, AvgLap:287, Avg:295, HasPass:303, RelGap:306, RaceGap:338, Cp:356, Wrap:362, BestFile:370, SaveBest:378, LoadBest:392

**TrackMap.cs** (91 linhas)
- `TrackMap` (linha 12) — Traçado da pista aprendido pelas posições dos carros e salvo por pista em "mapas" (600 pontos x;z). Chamado pelo App.Tick; quem usa é a corrida de exemplo da prévia do painel (DemoTrack), que só lê. O widget que desen...
  - métodos: TrackMap:23, FileName:25, Reset:32, Update:55, Save:77

## Painel

**Controles.cs** (421 linhas)
- `Lz` (linha 10) — Peças do visual 2.0 do launcher: cores, ícones e controles desenhados (cartão, chave, botão, lista).
  - métodos: Lz:19, SetScale:21, S:29, ScaleFor:35, Round:43, Back:57, FillRound:65, StrokeRound:70, Icon:76
- `RoundPanel` (linha 119) — Cartão arredondado com borda fina. BackColor é a cor de trás (cantos); Fill, a do cartão.
  - métodos: RoundPanel:123, OnPaint:124
- `Toggle` (linha 134) — Chave de liga e desliga (com texto opcional à direita). Continua sendo um CheckBox para o resto do código.
  - métodos: Toggle:136, GetPreferredSize:141, OnPaint:146
- `ChipToggle` (linha 161) — Etiqueta de escolha (ex.: "Corrida" em "Aparece em").
  - métodos: ChipToggle:163, GetPreferredSize:168, OnPaint:169
- `PillButton` (linha 182) — Botão arredondado: primário (azul) ou comum (contorno).
  - métodos: PillButton:186, OnMouseEnter:191, OnMouseLeave:192, OnPaint:193
- `NavItem` (linha 207) — Item do menu lateral: ícone, texto e marca azul quando selecionado.
  - métodos: NavItem:212, OnMouseEnter:217, OnMouseLeave:218, OnPaint:219
- `KeyChip` (linha 234) — Etiqueta com a tecla de atalho de uma ação.
  - métodos: KeyChip:236, GetPreferredSize:237, OnPaint:238
- `StatusDot` (linha 249) — Bolinha de estado (verde conectado, amarelo aguardando...).
  - métodos: StatusDot:253, OnPaint:254
- `Slider` (linha 267) — Controle deslizante (tamanho do widget).
  - métodos: Slider:278, FromMouse:279, OnMouseDown:284, OnMouseMove:285, OnMouseUp:286, OnPaint:287
- `WidgetList` (linha 300) — Lista de widgets por grupo, cada um com a sua chave. Clique na linha seleciona; na chave, liga ou desliga.
  - métodos: WidgetList:311, Add:313, SetItemChecked:314, RowY:322, Hit:333, OnMouseMove:339, OnMouseLeave:340, OnMouseDown:341, OnPaint:352
- `WidgetPreview` (linha 382) — Prévia do widget selecionado, sobre um fundo que lembra a pista.
  - métodos: WidgetPreview:386, SetImage:387, Dispose:388, OnPaint:389

**PanelForm.Atalhos.cs** (111 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildHotkeys:19, Recorded:59, LoadHotkeys:82, UpdateHotkeyStatus:89

**PanelForm.cs** (262 linhas)
- `PanelForm` (linha 12) — Painel de controle: estado do jogo, widgets, posições na tela, atalhos e opções gerais.
  - métodos: ScaleNew:25, ShowMinimizedQuiet:47, TestShow:70, TestPage:80, PanelForm:89, AskQuit:156, OnFormClosing:158, OnVisibleChanged:171, OnResize:177, NavButton:191, Btn:196, CapLbl:202, Lbl:207, Wrap:212, Page:217, Num:225, Chk:232, Confirm:239, ShowPage:241, LoadAll:253, Changed:260

**PanelForm.Geral.cs** (121 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildGeneral:18, ExportConfig:72, ImportConfig:90, LoadGeneral:106

**PanelForm.Inicio.cs** (125 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildHome:20, Tile:66, Card:79, KeyOrNone:84, RefreshLive:86

**PanelForm.Layout.cs** (153 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildLayout:26, Virtual:59, Map:62, WidgetRect:71, HitTest:78, PaintCanvas:90, CanvasDown:119, CanvasMove:132, CanvasUp:143

**PanelForm.Widgets.cs** (354 linhas)
- `PanelForm` (linha 11)
  - métodos: I:30, Pct:32, F:33, B:34, C:35, BuildWidgets:67, SetNum:145, TestRestore:152, RestoreWidget:154, LoadWidget:170, UpdatePreview:194, PageList:215, BuildPageTabs:227, TestClickPageTab:261, BuildPageSwitches:268, BuildOptions:295

**PreviewSample.cs** (65 linhas)
- `PreviewSample` (linha 13) — Corrida de exemplo só para a prévia do painel: tem a própria demonstração, e os próprios widgets, então não mexe nos widgets da tela nem depende do jogo. Usa as opções do overlay.ini (compacta, volante...), para a pré...
  - métodos: PreviewSample:22, Advance:32, Draw:44

## Testes

**Bench.cs** (717 linhas)
- `Bench` (linha 16) — Medição de custo: desenha cada widget várias vezes com a corrida de demonstração e cronometra o desenho e a entrega da imagem. Compara o caminho antigo (v1.3) com o otimizado no mesmo processo. Uso: AMS2Overlay.exe --...
  - métodos: Run:18, Pass:30, RunWindows:85, HotkeysTest:144, TrackDemoTest:362, LayoutV2Test:383, PanelTest:440, ManualShots:520, GameInFront:576, CameraTest:588, LayoutTest:669, Step:709

**Program.AnaliseTeste.cs** (212 linhas)
- `Program` (linha 12)
  - métodos: AnalysisTest:19

**Program.Testes.cs** (634 linhas)
- `Program` (linha 19)
  - métodos: SelfTest:21, PagesTest:52, FuelTest:228, TextTest:312, AuditTest:363, TransferTest:464, Snapshot:570

## Visual

**FrameSurface.cs** (122 linhas)
- `FrameSurface` (linha 16) — Superfície de desenho de um widget, reaproveitada entre quadros. Desenha direto numa seção DIB de 32 bits pré-multiplicada, o formato que o UpdateLayeredWindow consome: nada é alocado nem copiado por quadro. Também co...
  - métodos: Ensure:46, Render:64, SimulatePresent:90, Invalidate:98, Free:100, Dispose:116

**OverlayWindow.cs** (328 linhas)
- `OverlayWindow` (linha 10) — Janela sem borda, sempre no topo, com transparência por pixel. Travada: cliques passam para o jogo.
  - métodos: OverlayWindow:38, BaseFor:84, BaseScale:89, Scale:98, Draw:109, DrawContent:125, PlaceContent:163, Due:166, Render:178, Dispose:205, KeepOnTop:211, InGrip:225, InRightEdge:232, InBottomEdge:233, Rows:235, SetStretch:238, SetWidgetScale:253, OnMouseDown:261, OnMouseMove:273, OnMouseUp:289, WndProc:297, OnMove:318, SavePos:320

**Theme.cs** (635 linhas)
- `Theme` (linha 17) — Sistema visual dos widgets. Tipografia DIN (Bahnschrift, vem no Windows 10/11) com números de largura fixa, painéis escuros translúcidos com contorno (legíveis sobre céu claro ou asfalto escuro) e cores com significad...
  - métodos: BeginFrame:56, FKey:65, Scaled:76, Admit:91, Put:100, BlitDev:112, NewSprite:118, TextWidth:126, TxtCached:138, NumberSprite:201, ShapeCached:230, Ellipse:259, Static:267, FontExists:294, F:299, Num:306, Effective:325, Sz:335, M:337, MB:338, S:340, SB:341, N:343, NB:344, B:347, Fmt:356, CharWidth:374, Advance:387, Measure:396, Txt:407, TxtDirect:416, Caption:433, Fill:439, RoundPath:445, Round:458, Panel:467, PanelDirect:473, Header:483, HeaderBg:491, Chip:507, Bar:514, Lerp:524, WithAlpha:530, Heat:533, On:545, LapTime:547, SecTime:555, Clock:562, AuditAdd:577, AuditText:579, ClearCache:604, Prepare:610, ClassColor:619
- `SameFont` (linha 629) — Compara fontes pelo objeto (referência), não pelo valor: cada Font criada pelo Theme tem papel próprio.
  - métodos: Equals:632, GetHashCode:633

**ToastPainter.cs** (33 linhas)
- `ToastPainter` (linha 11) — Aviso rápido no alto da tela quando um atalho muda algo ("Widgets ocultos", "Demonstração ligada"...). Ideia tirada dos overlays do mercado: todo comando tem retorno visual, mesmo com o jogo pausado e os widgets escon...
  - métodos: ToastPainter:16, Measure:18, Paint:24

## Widgets

**DefaultLayout.cs** (41 linhas)
- `DefaultLayout` (linha 10) — Layout padrão (v4.3): o do autor no prod em 16/11 (QHD 2560 x 1440), com a posição em fração da tela para valer em qualquer resolução. Vale para quem instala do zero, para "Padrão" e para "Restaurar este widget". Quem...
  - métodos: Apply:34

**Painter.cs** (148 linhas)
- `Painter` (linha 10) — Desenha um widget em coordenadas lógicas (a escala é aplicada pela janela).
  - métodos: Painter:21, HasContent:24, Tick:25, Wm:39, Hm:41, Heads:44, HeadH:45, Frame:48, TrackBestSector:60, IsRace:74, InPit:76, Tag:82, MultiClass:84, TimeLeft:98, Progress:108, SessionName:123, LapDiff:138

## Widgets\Pilotagem

**CarPainter.cs** (71 linhas)
- `CarPainter` (linha 10)
  - métodos: CarPainter:13, Items:18, HasContent:34, F:36, Measure:38, Paint:47

**DashPainter.cs** (72 linhas)
- `DashPainter` (linha 10)
  - métodos: DashPainter:14, Measure:15, Paint:17

**DeltaPainter.cs** (142 linhas)
- `DeltaPainter` (linha 10)
  - métodos: DeltaPainter:14, ShowIdeal:15, Measure:16, Tick:26, SectorColor:45, Ideal:54, Paint:68

**FlagPainter.cs** (103 linhas)
- `FlagPainter` (linha 10)
  - métodos: FlagPainter:13, Content:15, HasContent:51, Shown:57, Measure:65, Paint:71

**FuelPainter.cs** (65 linhas)
- `FuelPainter` (linha 10)
  - métodos: FuelPainter:13, Measure:14, Paint:16

**InputsPainter.cs** (100 linhas)
- `InputsPainter` (linha 10)
  - métodos: Dims:21, InputsPainter:28, Steer:29, Measure:30, Values:32, Tick:39, Paint:47, DrawTrace:79, VBar:92

**MfdPainter.cs** (415 linhas)
- `MfdPainter` (linha 15) — Um painel só, com páginas trocadas por atalho (teclado, botão ou d-pad do volante): relativo, tempos, pneus, combustível, pista e estratégia. Inspirado no painel multifunção dos simuladores de endurance, no visual 2.0...
  - métodos: MfdPainter:24, Measure:25, Pages:28, Current:40, Nav:47, Paint:64, Icon:90, Sep:111, Row:114, L:120, LapsLeft:123, Relative:142, RelRow:166, Timing:184, Tyres:232, Pressure:259, Fuel:269, FuelLine:304, TrackInfo:321, SessionLabel:350, Strategy:364

**PenaltyPainter.cs** (116 linhas)
- `PenaltyPainter` (linha 14) — Sua punição em destaque e o que fazer (desclassificado, drive-through, stop &amp; go, advertência ou volta inválida), com os contadores da sessão embaixo. Aparece só quando há algo. Dados: PenaltyTracker.
  - métodos: PenaltyPainter:17, TagColors:22, Me:34, Now:40, HasContent:57, Shown:59, Measure:67, Paint:74

**RelativePainter.cs** (73 linhas)
- `RelativePainter` (linha 10)
  - métodos: RelativePainter:19, Side:20, Measure:21, Paint:25, DrawRow:54

**SessionPainter.cs** (60 linhas)
- `SessionPainter` (linha 10)
  - métodos: SessionPainter:13, Parts:16, Measure:33, Paint:43

**StandingsPainter.cs** (178 linhas)
- `StandingsPainter` (linha 10)
  - métodos: KeepOnScreen:20, Pens:25, Dims:26, StandingsPainter:27, MaxRows:28, Order:35, Show:48, Tick:64, Measure:78, Paint:86

**TyresPainter.cs** (67 linhas)
- `TyresPainter` (linha 10)
  - métodos: TyresPainter:13, Measure:14, ToPsi:16, Paint:24, Tyre:37

**Ui.cs** (58 linhas)
- `Ui` (linha 13) — Peças do visual 2.0 dos widgets de pilotagem: vidro escuro arredondado, sem faixa de título, um número principal por widget e cor só com significado. A linha do jogador é a única com cor cheia.
  - métodos: MeRow:23, Pos:26, ClassBar:33, Box:36, Track:39, Cell:47, LabelValue:50

Total: 10397 linhas em 57 arquivos.
