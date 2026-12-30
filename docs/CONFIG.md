# overlay.ini

Fica ao lado do exe. Formato `[secao]` + `chave=valor`, lido por `Config` (`src\Aplicativo\Config.cs`):
- `GetB` aceita `1`, `0`, `true` e `false`;
- números são gravados com ponto;
- uma chave ausente usa o padrão do código.

O painel grava na hora (`Changed()`). Um arquivo editado à mão vale depois de "Recarregar" no painel ou de reiniciar.

## [geral]
| Chave | Padrão | O que faz |
|---|---|---|
| `travado` | 1 | travado: o clique atravessa; destravado: arrasta e redimensiona |
| `demo` | 0 | corrida falsa no lugar do jogo |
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

## [analise] (v5.6)
| Chave | Padrão | O que faz |
|---|---|---|
| `gravar` | 1 | grava cada volta completa em `voltas\` para a Análise de voltas |
| `porta` | 8790 | porta da página da Análise (`http://localhost:8790/analise.html`); até a 5.9.2 ficava em `[transmissao]` |

## Transmissão (saiu na v7.0)
Na primeira execução da 7.0, `BroadcastCleanup` tira do ini as seções `[transmissao]`, `[batalha_pistas]` e `[tv_*]`, as chaves `modo`, `demo_tv*` e as marcas de migração da TV em `[geral]`, e os atalhos `resultado`, `sigla_nome` e `modo`. A cópia de antes fica em `overlay.ini.antes-7.0`.

## [atalhos]
`travar`, `mostrar`, `painel`, `restaurar` e os do painel de páginas (abaixo).
- Valor: texto como `Ctrl+Alt+L`, `Ctrl+1`, `F5`, `Num 9` ou `Nenhum`.
- Padrões em `Hotkeys.cs`: Ctrl+Q, Ctrl+W, `Nenhum` e Ctrl+T.

## [clima]
Removido na v4.4 junto com o widget de Clima. A seção pode continuar no ini de quem já usava, sem efeito.

## Por widget: `[<chave>]`
- Todas: `ativo`, `escala`, `x`, `y` (posição do conteúdo em pixels da tela) e `sessao_treino`, `sessao_classificacao`, `sessao_corrida` (aparece em...).
- Com largura/altura próprias (pedais, relativo, classificacao): `largura` e `altura` em % (100 = padrão, 60 a 400). Sem migração: a falta da chave vale 100.
- Punições: `[punicoes] contadores` e `segundos_invalida`.
- v5.8: `[classificacao] punicoes` (sim: coluna Pun. com a punição de agora de cada piloto). Migração única `geral.migr_pun_classificacao` (só muda o `x` de quem passaria da borda direita; cópia em `overlay.ini.antes-5.8`).
- As opções específicas estão em `docs\WIDGETS.md`.

## [paginas] (v4.0)
- `pagina`: página atual (`relativo`, `tempos`, `pneus`, `combustivel`, `pista`, `estrategia`).
- `lista`: páginas ligadas e a ordem, separadas por vírgula.
- `pagina_inicial` (v4.3): página ao abrir o overlay (`ultima` = continua na que estava).
- `tempos_delta`: 1 = diferenças, 0 = tempos dos setores. `meta_voltas`: meta de economia (0 a 5).
- `[atalhos] pagina_seguinte`, `pagina_anterior`, `pagina_cima`, `pagina_baixo`: tecla (`Ctrl+Alt+Right`) ou volante (`Joy1:B5`, `Joy1:Cima` / `Baixo` / `Esq` / `Dir`).
