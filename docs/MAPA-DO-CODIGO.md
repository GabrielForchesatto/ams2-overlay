# Mapa do código

> Gerado por `tools\mapa.ps1` em 2026-12-22 20:11. Não edite à mão: rode o script de novo.

## Aplicativo

**App.Atalhos.cs** (228 linhas)
- `App` (linha 17)
  - métodos: Toast:20, KeyText:29, ApplyHotkeys:45, IsGameWindow:93, UpdateGameKeys:119, SuspendHotkeys:139, UpdateShortcutLabels:142, Label:152, OnHotkey:161, ToastFor:178, LogHotkey:210

**App.Bandeja.cs** (186 linhas)
- `App` (linha 17)
  - métodos: ShowPanel:19, GameRunning:38, StartBroadcast:51, StartServer:57, OpenAnalysis:71, BroadcastUrl:80, LaunchGame:84, BuildTray:90, Choice:147, StartupEnabled:171, ToggleStartup:175

**App.cs** (465 linhas)
- `App` (linha 17)
  - métodos: GameInFront:45, SessionKey:71, SetMode:82, App:89, SetShowAll:259, SetFps:261, Refresh:268, StatusText:284, SetLocked:295, ReloadConfig:305, Tick:315, Quit:448

**App.Demo.cs** (134 linhas)
- `App` (linha 17)
  - métodos: RecoverFromTvDemo:23, SetTvDemo:40, StageTrack:70, RememberTrack:90, SetDemo:124

**App.Layout.cs** (270 linhas)
- `App` (linha 17)
  - métodos: AnchorScale:27, Anchor:34, AnchorScaleAll:46, ReflowV2:85, MigrateV2:124, MigrateBase:152, RestoreView:202, OnAnyScreen:222, ResetPositions:232, ResetPosition:238, MoveWidget:245, WidgetSize:253

**Config.cs** (107 linhas)
- `Config` (linha 13) — Arquivo overlay.ini simples: [secao] chave=valor.
  - métodos: Config:20, Load:22, Save:38, Set:55, Set:65, Set:66, Set:67, RemoveSection:70, Has:77, Get:83, GetF:90, GetI:96, GetB:101

**ConfigTransfer.cs** (250 linhas)
- `ConfigTransfer` (linha 19) — v3.4: as configurações do usuário sobrevivem à atualização. - Cada abertura anota a pasta do programa em HKCU\Software\AMS2Overlay ("pasta"). - Aberto numa pasta sem overlay.ini (versão nova extraída em outro lugar), ...
  - métodos: Norm:29, LastFolder:31, Remember:38, ImportFromPrevious:53, RunKeyExe:59, DefaultFolders:76, FindPrevious:87, ImportFromPrevious:124, CopyMissing:142, CopyFileIfMissing:151, WithoutOldKeys:160, Export:174, AddText:196, Import:209

**Ctx.cs** (24 linhas)
- `Ctx` (linha 13) — Tudo o que um widget precisa para desenhar um quadro.

**Program.cs** (200 linhas)
- `Program` (linha 17)
  - métodos: Sync:33, Main:38, CloseOtherChannel:110, HoldChannel:124, CloseOtherTest:137, AllPainters:149, AllPaintersRaw:151, Logo:162, WriteIcon:179

## Atalhos

**HotkeyBox.cs** (131 linhas)
- `HotkeyBox` (linha 15) — Caixa que grava um atalho: clique, aperte a tecla ou combinação e pronto. Grava exatamente o que foi apertado (8, Num 9, Ctrl + 9, Alt + F2...). Esc cancela.
  - métodos: HotkeyBox:24, JoyTick:41, Start:51, Cancel:66, OnMouseDown:73, OnLostFocus:74, IsInputKey:75, ProcessCmdKey:80, ProcessDialogKey:86, WndProc:88, Record:104, OnPaint:116

**HotkeyDedupe.cs** (32 linhas)
- `HotkeyDedupe` (linha 15) — Com o AMS2 na frente, o mesmo aperto pode chegar duas vezes: pelo registro do Windows (se o jogo deixar passar) e pela leitura direta. Vale o primeiro; o da outra origem é ignorado se a hora do aperto ficar a menos de...
  - métodos: Accept:20

**Hotkeys.cs** (186 linhas)
- `Hotkeys` (linha 18) — Ações com tecla de atalho e o texto que vai no overlay.ini ([atalhos]). Formato guardado: "8", "NumPad9", "Ctrl+9", "Ctrl+Alt+L", "Shift+F5", "Nenhum". v4.4: todo atalho de teclado vale só com o AMS2 em primeiro plano...
  - métodos: Get:46, Everywhere:49, IsGlobal:52, ModsFrom:54, IsModifierKey:59, Parse:66, KeyFromToken:96, Format:113, Display:122, DisplayMods:131, KeyName:139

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

**DemoSource.cs** (323 linhas)
- `DemoSource` (linha 11) — Gera uma corrida falsa para testar e posicionar os widgets sem o jogo aberto.
  - métodos: StartTv:40, Pace:49, DemoSource:60, DemoSource:63, SpeedFactor:124, Step:131, Clamp:314, TrackXZ:316

**DemoTrack.cs** (124 linhas)
- `DemoTrack` (linha 14) — Pista real para a demonstração: local e traçado como o jogo publica, comprimento e o traçado aprendido (mapas\, 600 pontos x;z ao longo da volta). Calcula também a velocidade ao longo da volta pela curvatura do traçado.
  - métodos: Load:25, BuildSpeed:68, Index:102, At:111, Speed:118

## Jogo

**LapRecorder.cs** (345 linhas)
- `LapRecorder` (linha 18) — v5.6: grava cada volta inteira do carro em foco para a Análise de voltas (transmissao\analise.html). Um ponto a cada ~5 m de pista: tempo, velocidade, freio, acelerador, volante, marcha e posição no mundo. - Só entra ...
  - métodos: LapRecorder:54, Update:56, Flush:108, Remember:110, Drop:111, NewSession:113, Open:126, AtLine:135, Fill:143, Close:153, Finish:166, Save:176, Write:199
- `LapStore` (linha 226) — v5.6: lê as voltas gravadas para a página de análise (/api/voltas e /api/voltas/sessão).
  - métodos: LoadIndex:236, SaveIndex:254, Forget:268, Lines:270, List:281, Summary:304, Session:329

**PenaltyTracker.cs** (118 linhas)
- `PenaltyTracker` (linha 12) — Punições de todos os pilotos na sessão (v2.4). O jogo só publica o estado de agora: drive-through ou stop &amp; go pendente (mPitSchedule / mPitSchedules), bandeira preta e branca (advertência), preta (desclassificado...
  - métodos: Get:36, Update:42, Add:88, Active:98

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

## Painel

**Controles.cs** (462 linhas)
- `Lz` (linha 10) — Peças do visual 2.0 do launcher: cores, ícones e controles desenhados (cartão, chave, botão, lista).
  - métodos: Lz:19, SetScale:21, S:29, ScaleFor:35, Round:43, Back:57, FillRound:65, StrokeRound:70, Icon:76
- `RoundPanel` (linha 124) — Cartão arredondado com borda fina. BackColor é a cor de trás (cantos); Fill, a do cartão.
  - métodos: RoundPanel:128, OnPaint:129
- `Toggle` (linha 139) — Chave de liga e desliga (com texto opcional à direita). Continua sendo um CheckBox para o resto do código.
  - métodos: Toggle:141, GetPreferredSize:146, OnPaint:151
- `ChipToggle` (linha 166) — Etiqueta de escolha (ex.: "Corrida" em "Aparece em").
  - métodos: ChipToggle:168, GetPreferredSize:173, OnPaint:174
- `PillButton` (linha 187) — Botão arredondado: primário (azul) ou comum (contorno).
  - métodos: PillButton:191, OnMouseEnter:196, OnMouseLeave:197, OnPaint:198
- `NavItem` (linha 212) — Item do menu lateral: ícone, texto e marca azul quando selecionado.
  - métodos: NavItem:217, OnMouseEnter:222, OnMouseLeave:223, OnPaint:224
- `OptionCard` (linha 239) — Opção grande de escolha única (modo piloto / transmissão): título, descrição e o atalho.
  - métodos: OptionCard:244, OnMouseEnter:249, OnMouseLeave:250, OnPaint:251
- `KeyChip` (linha 275) — Etiqueta com a tecla de atalho de uma ação.
  - métodos: KeyChip:277, GetPreferredSize:278, OnPaint:279
- `StatusDot` (linha 290) — Bolinha de estado (verde conectado, amarelo aguardando...).
  - métodos: StatusDot:294, OnPaint:295
- `Slider` (linha 308) — Controle deslizante (tamanho do widget).
  - métodos: Slider:319, FromMouse:320, OnMouseDown:325, OnMouseMove:326, OnMouseUp:327, OnPaint:328
- `WidgetList` (linha 341) — Lista de widgets por grupo, cada um com a sua chave. Clique na linha seleciona; na chave, liga ou desliga.
  - métodos: WidgetList:352, Add:354, SetItemChecked:355, RowY:363, Hit:374, OnMouseMove:380, OnMouseLeave:381, OnMouseDown:382, OnPaint:393
- `WidgetPreview` (linha 423) — Prévia do widget selecionado, sobre um fundo que lembra a pista.
  - métodos: WidgetPreview:427, SetImage:428, Dispose:429, OnPaint:430

**PanelForm.Atalhos.cs** (111 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildHotkeys:19, Recorded:59, LoadHotkeys:82, UpdateHotkeyStatus:89

**PanelForm.cs** (264 linhas)
- `PanelForm` (linha 12) — Painel de controle: estado do jogo, widgets, posições na tela, atalhos e opções gerais.
  - métodos: ScaleNew:25, ShowMinimizedQuiet:47, TestShow:70, TestPage:80, PanelForm:89, AskQuit:157, OnFormClosing:159, OnVisibleChanged:172, OnResize:178, NavButton:192, Btn:197, CapLbl:203, Lbl:208, Wrap:213, Page:218, Num:226, Chk:233, Confirm:240, ShowPage:242, LoadAll:255, Changed:262

**PanelForm.Geral.cs** (122 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildGeneral:18, ExportConfig:72, ImportConfig:90, LoadGeneral:106

**PanelForm.Inicio.cs** (144 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildHome:21, Tile:75, Card:88, KeyOrNone:93, RefreshLive:95

**PanelForm.Layout.cs** (154 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildLayout:26, Virtual:60, Map:63, WidgetRect:72, HitTest:79, PaintCanvas:91, CanvasDown:120, CanvasMove:133, CanvasUp:144

**PanelForm.Transmissao.cs** (163 linhas)
- `PanelForm` (linha 11)
  - métodos: BuildBroadcast:29, Faint:105, SyncBattle:108, SetBcColor:122, LoadBroadcast:130, RefreshBroadcast:142

**PanelForm.Widgets.cs** (386 linhas)
- `PanelForm` (linha 11)
  - métodos: I:32, Pct:34, F:35, B:36, C:37, T:38, BuildWidgets:89, SetNum:167, TestRestore:175, RestoreWidget:177, LoadWidget:193, UpdatePreview:217, PageList:238, BuildPageTabs:250, TestClickPageTab:284, BuildPageSwitches:291, BuildOptions:318

**PreviewSample.cs** (105 linhas)
- `PreviewSample` (linha 13) — Corrida de exemplo só para a prévia do painel: tem a própria demonstração, os próprios widgets e o próprio estado da transmissão, então não mexe nos widgets da tela nem depende do jogo. Usa as opções do overlay.ini (c...
  - métodos: PreviewSample:24, Advance:35, Draw:50

## Testes

**Bench.cs** (880 linhas)
- `Bench` (linha 16) — Medição de custo: desenha cada widget várias vezes com a corrida de demonstração e cronometra o desenho e a entrega da imagem. Compara o caminho antigo (v1.3) com o otimizado no mesmo processo. Uso: AMS2Overlay.exe --...
  - métodos: Run:18, Pass:30, RunWindows:86, RunBroadcastTest:142, HotkeysTest:183, TvDemoTest:401, TrackDemoTest:469, LayoutV2Test:519, PanelTest:582, ManualShots:657, GameInFront:713, CameraTest:725, LayoutTest:806, TvScreen:847, Step:871

**Program.AnaliseTeste.cs** (230 linhas)
- `Program` (linha 12)
  - métodos: AnalysisTest:19

**Program.Testes.cs** (804 linhas)
- `Program` (linha 19)
  - métodos: SelfTest:21, PagesTest:52, FuelTest:309, RunningTest:396, TextTest:446, AuditTest:503, TransferTest:618, Snapshot:711

## Transmissao

**BModel.cs** (88 linhas)
- `BCar` (linha 14) — Um carro no modelo da transmissão.
- `BSectors` (linha 35) — v5.2: S1, S2, S3 e VOLTA do carro em foco. Cor: "roxo", "verde", "amarelo" ou "" (branco). Atual: setor correndo (-1: nenhum).
- `BImprove` (linha 46) — v5.5: alerta de volta melhor (treino e classificação): o piloto, o S1 + S2 desta volta e as diferenças, já em texto.
- `BEvent` (linha 56)
  - métodos: Car:85, IndexOf:86
- `BPen` (linha 59) — Linha da lista de punições da TV. Tipo: DT, SG, ADV, DSQ ou OK (cumpriu).
  - métodos: Car:85, IndexOf:86
- `BModel` (linha 62) — Tudo o que os gráficos de transmissão mostram, num instante.
  - métodos: Car:85, IndexOf:86

**BroadcastServer.cs** (238 linhas)
- `BroadcastServer` (linha 22) — Servidor HTTP mínimo, só no próprio PC (127.0.0.1 e ::1): serve as páginas da pasta "transmissao" e os dados ao vivo. O OBS carrega as páginas como "Fonte de navegador". /transmissao/... arquivos (HTML/CSS/JS/imagens)...
  - métodos: BroadcastServer:46, Start:48, SetState:58, SetMap:59, Accept:61, OnAccept:66, ReadLine:76, Handle:89, OpenStream:128, Push:139, ReadEmbedded:184, ServeFile:192, Reply:210, Redirect:219, Dispose:225

**BroadcastState.cs** (496 linhas)
- `BroadcastState` (linha 17) — Monta o estado da transmissão (~10 vezes por segundo): classificação com gaps, carro em foco (a câmera), batalha mais próxima, eventos (volta mais rápida, boxes, ultrapassagens, abandonos, bandeiras, bandeirada) e mapa.
  - métodos: BattleLimit:29, BroadcastState:50, Sigla:58, Hex:75, TimeLeft:77, SessionName:85, Add:99, OfflineModel:105, Style:112, Update:129, ToJson:322, Detect:409

**Json.cs** (41 linhas)
- `J` (linha 14) — Ajuda para montar JSON sem biblioteca.
  - métodos: Q:16, F:38, B:39

**PilotBook.cs** (59 linhas)
- `PilotBook` (linha 14) — Nomes da liga: "transmissao\pilotos.csv" com nome_no_jogo;nome_na_tv;sigla;numero;cor (opcional).
  - métodos: PilotBook:21, Get:23, Reload:30

**SectorClock.cs** (255 linhas)
- `SectorClock` (linha 15) — v5.2: os 3 setores e a volta de cada carro, para o Piloto em foco (tela e OBS). - Setor fechado: o tempo do jogo (mCurrentSectorXTimes do carro) assim que o valor muda; se o jogo não mudar em 1,5 s, vale o que o overl...
  - métodos: Reset:46, Game:48, Update:54, RefSplit:117, Improving:129, Get:162, LeaderRef:203, Sec:224, Run:227, Color:234, LapColor:245

**TrackMap.cs** (198 linhas)
- `TrackMap` (linha 14) — Traçado da pista aprendido pelas posições dos carros (salvo por pista em "mapas").
  - métodos: TrackMap:41, FileName:43, Reset:50, Update:84, Save:118, Build:132, BuildSegments:167, Norm:189

## Visual

**FrameSurface.cs** (122 linhas)
- `FrameSurface` (linha 16) — Superfície de desenho de um widget, reaproveitada entre quadros. Desenha direto numa seção DIB de 32 bits pré-multiplicada, o formato que o UpdateLayeredWindow consome: nada é alocado nem copiado por quadro. Também co...
  - métodos: Ensure:46, Render:64, SimulatePresent:90, Invalidate:98, Free:100, Dispose:116

**OverlayWindow.cs** (328 linhas)
- `OverlayWindow` (linha 10) — Janela sem borda, sempre no topo, com transparência por pixel. Travada: cliques passam para o jogo.
  - métodos: OverlayWindow:38, BaseFor:84, BaseScale:89, Scale:98, Draw:109, DrawContent:125, PlaceContent:163, Due:166, Render:178, Dispose:205, KeepOnTop:211, InGrip:225, InRightEdge:232, InBottomEdge:233, Rows:235, SetStretch:238, SetWidgetScale:253, OnMouseDown:261, OnMouseMove:273, OnMouseUp:289, WndProc:297, OnMove:318, SavePos:320

**Theme.cs** (642 linhas)
- `Theme` (linha 17) — Sistema visual dos widgets. Tipografia DIN (Bahnschrift, vem no Windows 10/11) com números de largura fixa, painéis escuros translúcidos com contorno (legíveis sobre céu claro ou asfalto escuro) e cores com significad...
  - métodos: BeginFrame:57, FKey:66, Scaled:77, Admit:92, Put:101, BlitDev:113, NewSprite:119, TextWidth:127, TxtCached:139, NumberSprite:202, ShapeCached:231, Cached:260, Ellipse:266, Static:274, FontExists:301, F:306, Num:313, Effective:332, Sz:342, M:344, MB:345, S:347, SB:348, N:350, NB:351, B:354, Fmt:363, CharWidth:381, Advance:394, Measure:403, Txt:414, TxtDirect:423, Caption:440, Fill:446, RoundPath:452, Round:465, Panel:474, PanelDirect:480, Header:490, HeaderBg:498, Chip:514, Bar:521, Lerp:531, WithAlpha:537, Heat:540, On:552, LapTime:554, SecTime:562, Clock:569, AuditAdd:584, AuditText:586, ClearCache:611, Prepare:617, ClassColor:626
- `SameFont` (linha 636) — Compara fontes pelo objeto (referência), não pelo valor: cada Font criada pelo Theme tem papel próprio.
  - métodos: Equals:639, GetHashCode:640

**ToastPainter.cs** (33 linhas)
- `ToastPainter` (linha 11) — Aviso rápido no alto da tela quando um atalho muda algo ("Widgets ocultos", "Demonstração ligada"...). Ideia tirada dos overlays do mercado: todo comando tem retorno visual, mesmo com o jogo pausado e os widgets escon...
  - métodos: ToastPainter:16, Measure:18, Paint:24

## Widgets

**DefaultLayout.cs** (50 linhas)
- `DefaultLayout` (linha 10) — Layout padrão (v4.3): o do autor no prod em 16/11 (QHD 2560 x 1440), com a posição em fração da tela para valer em qualquer resolução. Vale para quem instala do zero, para "Padrão" e para "Restaurar este widget". Quem...
  - métodos: Apply:43

**Painter.cs** (150 linhas)
- `Painter` (linha 10) — Desenha um widget em coordenadas lógicas (a escala é aplicada pela janela).
  - métodos: Painter:23, HasContent:26, Tick:27, Wm:41, Hm:43, Heads:46, HeadH:47, Frame:50, TrackBestSector:62, IsRace:76, InPit:78, Tag:84, MultiClass:86, TimeLeft:100, Progress:110, SessionName:125, LapDiff:140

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

**PenaltyPainter.cs** (105 linhas)
- `PenaltyPainter` (linha 14) — Sua punição em destaque e o que fazer (desclassificado, drive-through, stop &amp; go, advertência ou volta inválida), com os contadores da sessão embaixo. Aparece só quando há algo. Dados: PenaltyTracker.
  - métodos: PenaltyPainter:17, Me:23, Now:29, HasContent:46, Shown:48, Measure:56, Paint:63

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

## Widgets\Transmissao

**TvBattlePainter.cs** (52 linhas)
- `TvBattlePainter` (linha 10)
  - métodos: TvBattlePainter:15, Measure:16, HasContent:17, Paint:19, Row:45

**TvEventsPainter.cs** (87 linhas)
- `TvEventsPainter` (linha 10)
  - métodos: TvEventsPainter:13, Recent:15, Measure:25, HasContent:31, Kind:33, Code:47, Paint:67

**TvFocusPainter.cs** (106 linhas)
- `TvFocusPainter` (linha 10)
  - métodos: TvFocusPainter:15, Tab:21, Measure:22, SecColor:24, PaintSectors:27, Tick:54, HasContent:59, Paint:65

**TvImprovePainter.cs** (53 linhas)
- `TvImprovePainter` (linha 12) — Alerta de volta melhor (treino e classificação), no molde da Batalha: aparece quando um piloto entra no setor 3 com o S1 + S2 mais rápido que o da melhor volta dele; mostra o parcial, a diferença para o P1, quanto gan...
  - métodos: TvImprovePainter:15, Measure:16, HasContent:17, Paint:21

**TvMapPainter.cs** (84 linhas)
- `TvMapPainter` (linha 10)
  - métodos: TvMapPainter:13, Ready:15, Strip:17, Bounds:19, Measure:27, Paint:34

**TvPainter.cs** (109 linhas)
- `TvPainter` (linha 14) — Gráficos de transmissão desenhados direto na tela (modo transmissão), sem depender do OBS. Visual 2.0: a mesma família dos widgets de pilotagem, com fundo sólido, corte angular e caixa alta, como gráfico de TV. Cada l...
  - métodos: TvPainter:16, Live:18, HasContent:19, Acc:20, Bonito:29, Upper:41, Slant:44, PosBlock:50, FlagStrip:57, Progress:80, Placeholder:103

**TvPenaltyPainter.cs** (65 linhas)
- `TvPenaltyPainter` (linha 14) — Quem está punido, de todos os pilotos: drive-through e stop &amp; go pendentes, desclassificados, advertências do último minuto e "cumpriu" dos últimos 30 s. Some quando não há nada. Dados: BModel.Punicoes (PenaltyTra...
  - métodos: TvPenaltyPainter:17, Rows:19, HasContent:20, Measure:22, Colors:29, Paint:40

**TvResultPainter.cs** (181 linhas)
- `TvResultPainter` (linha 10)
  - métodos: TvResultPainter:15, Rows:20, HasContent:25, Siglas:29, Who:30, ShowGain:32, GainText:33, Dif:44, BoardTitle:51, Layout:53, PaintGain:87, Sub:103, Height:110, Measure:111, Paint:113

**TvSessionPainter.cs** (96 linhas)
- `TvSessionPainter` (linha 10)
  - métodos: TvSessionPainter:13, Layout:16, Measure:29, Paint:38, Sep:66, Icon:68

**TvTimesPainter.cs** (107 linhas)
- `TvTimesPainter` (linha 23) — Só as colunas Melhor volta e Última volta, uma linha por posição (P1 em cima), sem nomes: o autor põe ao lado da lista de posições do jogo, que continua sendo a que troca a câmera. Desenhado pela Classificação da TV (...
  - métodos: GameStyle:32, Gap:33, PadV:34, Colors:36, Highlight:37, Pitch:39, Head:40, ShowBest:42, ShowLast:43, NCols:44, Width:45, Rows:46, Measure:54, Paint:60

**TvTimingTowerPainter.cs** (214 linhas)
- `TvTimingTowerPainter` (linha 16) — A torre do OBS (torre.html) desenhada na tela: título da copa e volta/tempo em cima, faixa da bandeira, a diferença alternando Intervalo e Diferença para o líder (opção transmissao.torre_gap), coluna Última, ▲▼ desde ...
  - métodos: TvTimingTowerPainter:19, Head:25, Last:26, MaxRows:27, Rows:28, Gains:29, Who:30, GainText:31, LeaderMode:34, ModeTitle:42, GapText:44, After:54, GapW:63, AnyPurple:77, Width:79, Height:97, Measure:98, Tick:100, Paint:111, Fill:192, PaintGain:201

**TvTowerPainter.cs** (35 linhas)
- `TvTowerPainter` (linha 16) — Classificação da transmissão (chave "tv_torre", mantida para não perder posição e opções do overlay.ini). Desde a 2.6 é só o quadro completo (nome, carro, diferença, melhor volta, inválidas), com os 12 primeiros por p...
  - métodos: TvTowerPainter:19, HasContent:28, Full:31, Measure:32, Paint:33

Total: 13586 linhas em 73 arquivos.
