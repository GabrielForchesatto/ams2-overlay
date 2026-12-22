# Widgets

A chave é a seção do widget no `overlay.ini` e o nome usado no código (`Painter.Key`). "Hz" é a taxa máxima de redesenho; sem valor, redesenha a cada quadro.

## Pilotagem (`src\Widgets\Pilotagem\`)
| Chave | Título | Classe / arquivo | Hz | Aparece quando | Opções (além de ativo, escala, x, y, sessao_*) |
|---|---|---|---|---|---|
| `relativo` | Relativo | `RelativePainter` | 10 | sempre | `largura` (%), `carros_cada_lado` (3; a borda de baixo muda) |
| `classificacao` | Classificação | `StandingsPainter` | 4 | sempre | `largura` (%), `compacta` (sim), `linhas` (14), `gap` (lider/intervalo), `punicoes` (sim: coluna Pun.) |
| `pedais` | Pedais | `InputsPainter` | quadro | sempre | `largura` (% = histórico mais longo), `altura` (%), `volante` (não), `entrada_bruta` (não) |
| `painel` | Painel | `DashPainter` | quadro | sempre | `troca_marcha` (0,96), `velocidade` (kmh/mph), `inverter_balanco` |
| `pneus` | Pneus | `TyresPainter` | 5 | sempre | `pressao` (psi/bar/kpa), `tres_temperaturas`, `freios`, `temp_ideal_min/max` (75/100) |
| `combustivel` | Combustível | `FuelPainter` | 2 | sempre | `margem_voltas` (0,5) |
| `delta` | Delta e tempos | `DeltaPainter` | 20 | sempre | `faixa_segundos` (2), `ideal` (sim: soma dos melhores setores) |
| `sessao` | Sessão | `SessionPainter` | 2 | sempre | nenhuma |
| `bandeira` | Bandeira | `FlagPainter` | 6 | há bandeira ou FCY (punições só com o widget `punicoes` desligado) | nenhuma |
| `punicoes` | Punições | `PenaltyPainter` | 6 | desclassificado, drive-through, stop & go, advertência ou volta inválida | `contadores` (sim: inválidas, advertências, cumpridas), `segundos_invalida` (5: tempo do aviso de volta inválida) |
| `carro` | Motor e danos | `CarPainter` | 2 | há alerta (temperatura perto do limite ou dano ≥ 0,5%) | `agua_max` (105), `oleo_max` (125) |

Peças comuns em `Ui.cs`: linha do jogador (`MeRow`), pílula de posição (`Pos`, dourada no P1), barra de classe, chip BOX, barra fina (`Track`), célula, rótulo e valor.

## Transmissão (`src\Widgets\Transmissao\`, base `TvPainter`)
| Chave | Título | Classe | Hz | Aparece quando | Opções |
|---|---|---|---|---|---|
| `tv_torre` | Classificação (TV) | `TvTowerPainter` (desenha com `TvResultPainter`) | 4 | conectado e não escondida pelo atalho do resultado (visível por padrão) | `linhas_quadro` (12; a borda de baixo muda), `punicoes` (etiqueta DT/SG/ADV/DSQ), `invalidas` (coluna). Desde a 2.6 só o quadro completo: a torre compacta repetia a lista do jogo (código antigo em `versoes\2.5-antes-da-classificacao-unica.zip`) |
| `tv_sessao` | Barra da sessão | `TvSessionPainter` | 2 | conectado | `transmissao.titulo` (título da copa, compartilhado), `mostrar_bandeira`, `mostrar_titulo`, `mostrar_sessao`, `mostrar_pista` (todas sim), `completa` (volta/tempo e clima) |
| `tv_piloto` | Piloto em foco | `TvFocusPainter` | 4 | há carro em foco | `auto` (só 10 s após trocar a câmera) |
| `tv_batalha` | Batalha | `TvBattlePainter` | 6 | dois carros a menos de `transmissao.batalha_segundos` | nenhuma |
| `tv_volta_melhor` | Volta melhor (v5.5) | `TvImprovePainter` | 6 | treino/classificação: piloto no setor 3 com S1 + S2 melhor que o da melhor volta dele | nenhuma |
| `tv_mapa` | Mapa da pista | `TvMapPainter` | 10 | conectado | `espelhar` |
| `tv_eventos` | Eventos | `TvEventsPainter` | 12 | há evento recente | `segundos` (8) |
| `tv_punicoes` | Punições | `TvPenaltyPainter` | 4 | há punição pendente, DSQ, advertência (60 s) ou "cumpriu" (30 s) | nenhuma. Na Classificação TV: `tv_torre.punicoes` (etiqueta DT/SG/ADV/DSQ) e `tv_torre.invalidas` (coluna no quadro expandido) |

**Punições (v2.5)**: `src\Jogo\PenaltyTracker.cs` (em `Tracker.Pen`) conta por piloto, por sessão, a partir das mudanças de estado que o jogo publica (`mPitSchedule(s)`, `mHighestFlagColour(s)`, `mLapInvalidated`/`mLapsInvalidated`, `mRaceStates`). O jogo não publica punição em segundos nem avisos de limite de pista.

**Largura e altura próprias (v2.4)**: o widget declara `CanWiden` / `CanHeighten` no `Painter` e lê `Wm(c)` / `Hm(c)` (chaves `largura` e `altura` em %, 60 a 400). Em listas, `RowsKey` faz a borda de baixo mudar o número de linhas. Mais espaço mostra mais conteúdo; nunca estica as letras. Arrastar: borda direita = largura, borda de baixo = altura, canto = tamanho.

Toda opção de TV que muda o que aparece **precisa ir também para o OBS**: um campo no `BModel`, depois `BroadcastState.Style` / `ToJson`, depois `transmissao\transmissao.js`.

## Receita: widget novo
1. Crie `src\Widgets\Pilotagem\XxxPainter.cs` (ou `Transmissao\TvXxxPainter.cs`) herdando `Painter` (ou `TvPainter`):
   - construtor: `base("chave", "Título", defX, defY)` e defina `Hz` (o `TvPainter` já põe `Group = "transmissao"`);
   - `Measure`, `Paint`, e se precisar `HasContent` e `Tick`.
2. Registre em `Program.AllPainters()` (`src\Aplicativo\Program.cs`). **A ordem importa**: ela define a ordem na lista do painel e os índices usados em `Bench.PanelTest`.
3. No painel (`src\Painel\PanelForm.Widgets.cs`): uma linha em `Desc` (descrição) e, se houver opções, em `Options`.
4. Prévia: se o widget só aparece em certas situações, force um exemplo em `PreviewSample.Draw`.
5. Siga `docs\DESIGN.md`: vidro (`Theme.Panel`), sem faixa de título, um número principal, cores com significado.
6. `tools\testar.ps1`, abra `testes\saida\snapshot\<chave>.png` e a prévia em `testes\saida\painel\`.
7. Documente aqui, no `CONFIG.md` (se houver opção) e no `LEIAME.md`.

## Painel de páginas (v4.0)
- Chave `paginas`, classe `MfdPainter` (`src\Widgets\Pilotagem\MfdPainter.cs`). Páginas em `AllPages`; cada uma é um método (`Relative`, `Timing`, `Tyres`, `Fuel`, `TrackInfo`, `Strategy`). `MfdPainter.Nav(cfg, dPagina, dVertical)` é chamado pelos atalhos 8 a 11.
- Página nova: acrescente em `AllPages` e `Titles`, um ícone em `Icon` e o `case` em `Paint`. Altura fixa (`BODY` = 190).
