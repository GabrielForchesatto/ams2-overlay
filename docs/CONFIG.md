# overlay.ini

Fica ao lado do exe. Formato `[secao]` + `chave=valor`, lido por `Config` (`src\Aplicativo\Config.cs`):
- `GetB` aceita `1`, `0`, `true` e `false`;
- números são gravados com ponto;
- uma chave ausente usa o padrão do código.

O painel grava na hora (`Changed()`). Um arquivo editado à mão vale depois de "Recarregar" no painel ou de reiniciar.

## [geral]
| Chave | Padrão | O que faz |
|---|---|---|
| `modo` | piloto | `piloto` (widgets de pilotagem) ou `transmissao` (gráficos de TV na tela) |
| `travado` | 1 | travado: o clique atravessa; destravado: arrasta e redimensiona |
| `demo` | 0 | corrida falsa no lugar do jogo |
| `demo_tv`, `demo_tv_modo`, `demo_tv_demo` | | marca da demonstração da TV e o que estava ligado antes dela; `RecoverFromTvDemo` desfaz se o overlay reiniciar no meio |
| `fps` | 30 | quadros por segundo do laço |
| `escala` | 1 | tamanho de todos os widgets |
| `escala_base` | auto | `auto` = altura do monitor / 1080 (FHD 1, QHD 1,33, 4K 2); um número fixa |
| `opacidade` | 1 | opacidade de todos os widgets |
| `ocultar_fora_da_pista` | 1 | some com os widgets no menu ou em pausa |
| `ocultar_fora_do_foco` | 1 | v4.4: esconde os widgets quando o AMS2 não está em primeiro plano (Alt+Tab); destravados continuam visíveis |
| `cabecalhos` | 1 | faixa de título (visual antigo; o 2.0 não usa) |
| `abrir_painel` | 1 | abre o painel ao iniciar (o `--bandeja` ignora) |
| `barra_de_tarefas` | 1 | ícone na barra de tarefas |
| `avisos` | 1 | aviso rápido na tela ao usar um atalho |
| `atalhos_em_tudo` | 0 | v4.4: atalhos do teclado valem fora do jogo também (sem a chave, vale a antiga `atalhos_simples_em_tudo`). Desligado: só com o AMS2 na frente, menos "Abrir este painel" com Ctrl/Alt |
| `grade_layout` | 1 | grade na página Layout |
| `ultima_pista_local/variacao/comprimento/categoria/volta` | | última pista vista no jogo: a demo usa essa pista e o ritmo da melhor volta |
| `visual` | | `2` = migração do layout do visual 2.0 já feita |

## [transmissao]
| Chave | Padrão | O que faz |
|---|---|---|
| `ativo` | 1 | servidor para o OBS ligado |
| `porta` | 8790 | porta do servidor (`http://localhost:8790`) |
| `titulo` | Minha Liga | título da copa: barra da sessão, torre, resultado e OBS |
| `cor` | #1ca6ff | cor de destaque dos gráficos de TV |
| `torre_gap` | alternar | `alternar`, `intervalo` ou `lider` |
| `batalha_segundos` | 1.0 | distância máxima para aparecer a batalha |

## [analise] (v5.6)
| Chave | Padrão | O que faz |
|---|---|---|
| `gravar` | 1 | grava cada volta completa em `voltas\` para a Análise de voltas |

## [atalhos]
`travar`, `mostrar`, `demo`, `painel`, `resultado`, `modo`, `restaurar`.
- Valor: texto como `Ctrl+Alt+L`, `Ctrl+1`, `F5`, `Num 9` ou `Nenhum`.
- Padrões em `Hotkeys.cs`: Ctrl+Alt+L, O, D, P, R, T, M.
- As teclas do autor hoje: Ctrl+1, Ctrl+2, demo `Nenhum`, Ctrl+9, Ctrl+4, Ctrl+5, Ctrl+0.

## [clima]
Removido na v4.4 junto com o widget de Clima. A seção pode continuar no ini de quem já usava, sem efeito.

## Por widget: `[<chave>]`
- Todas: `ativo`, `escala`, `x`, `y` (posição do conteúdo em pixels da tela) e `sessao_treino`, `sessao_classificacao`, `sessao_corrida` (aparece em...).
- Com largura/altura próprias (pedais, relativo, classificacao, tv_torre): `largura` e `altura` em % (100 = padrão, 60 a 400). Sem migração: a falta da chave vale 100.
- Punições (v2.5): `[punicoes] contadores`; `[tv_torre] punicoes` e `invalidas` (sim). Nas páginas do OBS, `resultado.html?invalidas=0` tira a coluna e `?linhas=N` muda os 12 pilotos.
- Classificação da TV (v2.6): `[tv_torre] linhas_quadro` (12). v2.8: `altura_linha`, `cabecalho_tempos`, `quadro_completo` (não: só Melhor e Última volta). v2.13: `acompanhar_jogo` (sim: uma linha por carro), `cores` (não), `destacar_camera` (não). v2.12: `colunas` (`ambas`, `ultima`, `melhor`). v2.10: `estilo` (`jogo`: 26 px, sem cabeçalho, como a lista do AMS2; `tv`: 32 px com cabeçalho). Migração única `geral.migr_tempos_jogo` (cópia em `overlay.ini.antes-2.10`). v5.1: `nome_piloto` (`sigla` padrão, `nome`; o atalho `[atalhos] sigla_nome`, Ctrl+S, troca) e `posicoes` (sim: posições ganhas/perdidas desde a largada, só na corrida), valem no quadro completo e no `torre.html` do OBS. Migração única `geral.migr_sigla` (cópia em `overlay.ini.antes-5.1`).
- v5.2: `[tv_piloto] setores` (sim: S1, S2, S3 e VOLTA em cima do nome; migração única `geral.migr_setores` sobe o `y` para a borda de baixo não mudar, cópia em `overlay.ini.antes-5.2`). v5.5: a aba ganhou a diferença para o líder (58 px); `geral.migr_setores_lider` sobe mais 22 px × escala quem já tinha a aba (cópia `overlay.ini.antes-5.5`). `[tv_cronometragem]` (TV: Torre, a do OBS na tela): `linhas` (24), `cabecalho` (sim), `ultima` (sim); a diferença segue `transmissao.torre_gap`.
- v5.8: `[classificacao] punicoes` (sim: coluna Pun. com a punição de agora de cada piloto). Migração única `geral.migr_pun_classificacao` (só muda o `x` de quem passaria da borda direita; cópia em `overlay.ini.antes-5.8`).
- Batalha por pista (v2.8): seção `[batalha_pistas]`, chave = local + traçado da pista (ex.: `Tarumã Internacional=1.5`); sem a chave vale `transmissao.batalha_segundos`. As chaves antigas da torre compacta (`linhas`, `largura`, `nomes`, `cabecalho`) ficam no ini sem uso.
- As opções específicas estão em `docs\WIDGETS.md`.

## [paginas] (v4.0)
- `pagina`: página atual (`relativo`, `tempos`, `pneus`, `combustivel`, `pista`, `estrategia`).
- `lista`: páginas ligadas e a ordem, separadas por vírgula.
- `pagina_inicial` (v4.3): página ao abrir o overlay (`ultima` = continua na que estava).
- `tempos_delta`: 1 = diferenças, 0 = tempos dos setores. `meta_voltas`: meta de economia (0 a 5).
- `[atalhos] pagina_seguinte`, `pagina_anterior`, `pagina_cima`, `pagina_baixo`: tecla (`Ctrl+Alt+Right`) ou volante (`Joy1:B5`, `Joy1:Cima` / `Baixo` / `Esq` / `Dir`).
