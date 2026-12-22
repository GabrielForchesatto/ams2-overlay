# Testes

`tools\testar.ps1` compila `testes\saida\ams2-teste.exe` e roda a bateria abaixo. Nada aparece na tela do autor e o foco não sai da janela dele. O resumo fica em `testes\saida\resumo.txt` e o script sai com código 1 se algo deu erro.

| Teste (no script) | Modo do exe | O que prova | Onde olhar |
|---|---|---|---|
| `snapshot` | `--snapshot pasta` | todos os widgets desenham com a corrida falsa (617 s: chuva e amarela); resultado, eventos, aviso, clima sem servidor | `snapshot\<chave>.png`, `_tela.png`, `_tela_tv.png` |
| `auditoria` | `--auditoria-teste pasta` | todos os widgets nas escalas 1, 1,133, 1,333 e 2, em três cenários (corrida, treino com nomes longos, widgets esticados a 200%): acusa texto **cortado**, **letra por letra** (palavra numa fonte de números) ou **fora do widget**. Erro se houver qualquer problema | `auditoria\auditoria.txt`, `folha_<cenário>_<escala>.png` |
| `analise` | `--analise-teste pasta [mapas] [porta] [segundos]` | voltas simuladas em Interlagos: o que entra e o que fica de fora, tempo oficial ou medido, uma sessão por arquivo, linha pela metade, servidor e custo por quadro. Com porta e segundos, deixa a página no ar em `/transmissao/analise.html` | `analise\analise.txt` |
| `selftest` | `--selftest arq` | o struct bate com o SharedMemory.h (tamanho 20.700 e offsets); com o jogo aberto, lê pista, carro e clima | `selftest.txt` |
| `atalhos` | `--atalhos-teste arq` | texto ↔ tecla (21), gravação (10), leitura direta com o "jogo" na frente e fora dele (7) | `atalhos-teste.txt` |
| `demo-tv` | `--demo-tv-teste pasta` | demonstração da TV: câmera, eventos (≥ 5), resultado; reinício no meio desfaz a demo | `demo-tv\demo-tv.txt` e capturas |
| `painel` | `--painel-teste pasta [escala]` (escala 1, 1.333 ou 2 simula FHD, QHD ou 4K) | o launcher desenha as 8 páginas e as prévias (janela escondida pelo DWM, sem bandeja nem atalhos); todo widget tem prévia; custo da prévia; foco intacto | `painel\*.png`, `previa-custo.txt`, `foco.txt` |
| `layout` | `--layout-teste ini pasta` | o layout do `overlay.ini` atual desenhado na tela inteira, antes e depois da escala pelo monitor | `layout\*.png` |
| `bench` (`-Completo`) | `--bench-janelas arq` | custo real com janelas de verdade fora da tela (-6000,-6000): ms por quadro, Hz, % de CPU, envios | `bench-janelas.txt` (referência: 18,6% de um núcleo com tudo ligado na escala 1,33) |

**Atenção ao "foco mudou: True"**: o teste olha a janela da frente antes e depois. Se o autor trocar de janela durante o teste, dá falso alarme. Para separar, rode de novo registrando a janela da frente a cada 100 ms.

## Outros modos (manuais)
| Modo | Para quê |
|---|---|
| `--bench arq` | custo só do desenho, sem janela |
| `--texto-teste pasta [chaves]` | torre, barra da sessão, piloto em foco e relativo nas escalas 1, 1,133 e 1,333, com e sem grid-fit e com e sem cache, para comparar a nitidez do texto |
| `--transmissao-teste pasta porta segundos [resultado]` | sobe o servidor do OBS com a demo para olhar as páginas no navegador (o ini é temporário: valores padrão) |
| `--layout-v2-teste copia.ini pasta` | como a migração do visual 2.0 reacomodaria um layout antigo |
| `--demo-pista-teste pasta local variacao comprimento [volta]` | demo numa pista real de `mapas\` |
| `--camera-teste arq [atraso]` | **mexe no jogo** (tecla para trocar a câmera); só com o autor pedindo e pronto |
| `--icon arq` | gera o ícone |
| `--sem-cache` (junto de outro modo) | desliga o cache de desenho do `Theme`, para comparar |

## Conferir que uma refatoração não mudou nada
Rode `--snapshot` com o exe antigo e com o novo e compare os PNG byte a byte. Na reestruturação de 14/11 as 24 imagens saíram idênticas.

## `--transferencia-teste pasta` (v3.4)
- Importação da pasta anterior (ini igual, mapas que já existem não são trocados, pasta antiga intacta, não repete), busca sem registro (vizinhas, Iniciar com o Windows, prioridade do registro) e Exportar/Importar (.ams2cfg sem a licença, token atual mantido, cópia antes-importar, arquivo malfeito não grava fora da pasta). Não toca no registro do Windows. Saída: `transferencia\transferencia.txt`; no `testar.ps1` como `transferencia`.

## `--correndo-teste pasta` (v3.5)
- Classificação TV no estilo jogo: carro na garagem (pela memória) e carro que abandonou ficam sem tempo, parada no box continua com tempo, altura igual. Gera `antes.png` e `depois.png`; no `testar.ps1` como `correndo`.

## `--combustivel-teste pasta` (v3.6)
- Pilotagem simulada (4000 m, 100 s, 2,5 L por volta): estimativa na volta de saída a partir de 20% fora do box, volta de saída e meia volta fora da média, medido no fim da volta, consumo lembrado numa sessão nova. Gera PNGs do widget em cada estado; no `testar.ps1` como `combustivel`.

## `--paginas-teste pasta` (v4.0)
- Painel de páginas: uma imagem por página (e `todas.png` se montada à mão), navegação com volta, cima/baixo, lista do ini, texto dos botões do volante, leitura com volante simulado (um aviso por aperto, volante desligado) e o custo real do `joyGetPosEx` em cada dispositivo. No `testar.ps1` como `paginas`.

## `--segurar-canal arq` e `--fechar-outro-teste arq` (v4.1)
- Provam o "um por vez" entre dois processos, com nomes próprios (não mexem no overlay aberto): um exe segura o canal; o exe do outro canal pede para ele sair e confere que liberou. Medido: 2-3 ms nos dois sentidos.
