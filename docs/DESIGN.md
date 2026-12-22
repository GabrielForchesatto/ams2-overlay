# Design (visual 2.0, aprovado em 13/11)

A proposta completa, com maquetes de tela cheia para piloto, TV e launcher, está em `design\proposta-design.html`. Referências que o autor citou: LMU, iRacing, ACC, RaceLab. Ele quer "bonito, minimalista", e mudança grande vem como proposta antes de implementar.

## Princípios
- **Sem faixa de título** nos widgets de pilotagem. Um número principal por widget, grande; o resto pequeno e apagado.
- **Cor com significado fixo**:
  - roxo = melhor da sessão;
  - verde = melhor pessoal ou bom;
  - amarelo = atenção;
  - laranja = alerta;
  - vermelho = crítico;
  - azul = você ou informação.
- **A sua linha** é a única com cor cheia (azul).
- **Texto nunca abaixo de 12 px lógicos** (`Theme.MinText`); a escala do monitor multiplica.
- **Pilotagem** = vidro escuro arredondado. **TV** = fundo sólido, corte angular e caixa alta.

## Widgets: `Theme` (`src\Visual\Theme.cs`)
| Token | Valor (A,R,G,B) | Uso |
|---|---|---|
| `Glass` | 196,11,13,17 | fundo de vidro (`Theme.Panel`: raio 10, contorno branco de 18 de alfa) |
| `Solid` | 242,10,12,16 | fundo dos gráficos de TV |
| `Text` / `Dim` / `Faint` | 242,244,247 / 172,180,192 / 124,132,145 | texto principal, secundário, apagado |
| `Accent` / `Ink` | 28,166,255 / 4,18,29 | azul de destaque; texto sobre o azul |
| `Green` `Yellow` `Orange` `Red` `Purple` | | significados acima |
| `Ahead` / `Behind` | 255,118,104 / 104,172,255 | carro com volta a mais / retardatário (relativo) |
| `Ui.Gold` + `GoldInk` | 226,185,59 | P1 |
| `TvPainter` Gold/Silver/Bronze | | pódio no resultado |

Fontes:
- **Bahnschrift** (DIN, vem no Windows): `M`/`MB` (números de largura fixa), `S`/`SB` (texto), `N`/`NB` (condensada; abaixo de 14 vira negrito).
- Use sempre `Theme.Txt`, `Theme.Measure` e `Theme.Fill`, `Round`, `Chip`, que passam pelo cache de desenho.
- Fontes de números (`M`/`MB`) são só para números: palavra ("LÍDER", "+1 VOLTA") vai sozinha para a fonte de texto do mesmo tamanho. Rode `--auditoria-teste` depois de mexer em widget.
- Suavização do texto: `TextRenderingHint.AntiAlias` (`Theme.Hint`), sem grid-fit, desde a v2.3; com grid-fit as letras pequenas saíam com peso desigual.

Medidas:
- Linhas de lista: `Ui.RH` = 30.
- Larguras atuais: Relativo 320, Classificação 520, Pedais 272, Painel 304×132, Combustível 272×100, Delta 368×150, Clima 320, Torre 248, Piloto em foco 880×74, Batalha e Eventos 336, Mapa 300.

## Launcher: `Lz` (`src\Painel\Controles.cs`)
- **Escala pelo monitor (v2.2)**, pedido do autor ("somos humanos lendo"). `Lz.K` = altura do monitor principal / 1080 (mínimo 1), limitada para a janela caber na área útil: FHD 1, QHD 1,33, 4K 2.
  - O painel é montado em **medidas lógicas de Full HD** (janela 980 × 640) e escalado no fim do construtor com `Form.Scale(K)`.
  - **Fontes** (`Lz.SetScale`) e **desenho dos controles** (raios, chaves, ícones, linhas da lista) multiplicam por `K` por conta própria, porque o `Scale` do WinForms não mexe em fonte nem no que é desenhado à mão.
  - Controles criados **depois** do construtor (opções do widget, em `BuildOptions`) precisam de `c.Scale(new SizeF(K, K))`.
  - Posição calculada a partir de uma largura medida (já na escala) precisa dividir por `K` antes, porque o `Scale` multiplica de novo (bug das etiquetas "Aparece em" no 4K).
  - Teste em outras escalas: `--painel-teste pasta 1|1.333|2`.
- **Cores**:
  - fundo `Bg` 17,19,23; lateral `Side` 22,25,30; cartão `Card` 27,31,38;
  - linhas `Line`/`Line2`; `Chip` 38,44,53;
  - azul `Acc` só no que está ligado ou selecionado.
- **Fontes** (× `K`): Segoe UI 10,5 (`Body`/`Bold`/`Small`), 10 (`Key`), 9,5 negrito em caixa alta para rótulos de seção (`Cap`), 17 (`Title`), 13 (`Big`). Na v2.3 o autor pediu o texto cinza de apoio maior: `Small` igualou ao `Body` e a hierarquia fica pela cor (`Dim`/`Faint`). Não volte a encolher.
- **Controles prontos**: `RoundPanel` (cartão), `Toggle` (chave; é um CheckBox), `ChipToggle`, `PillButton` (`Primary` = azul), `NavItem` (ícone + texto), `OptionCard` (escolha única com atalho), `KeyChip`, `StatusDot`, `Slider`, `WidgetList`, `WidgetPreview`.
- **Fundo dos controles desenhados**: use `Lz.Back(this)`, porque o `RoundPanel` pinta um preenchimento diferente do `BackColor`.
- **Textos da interface**: português com acento. Os textos antigos sem acento foram corrigidos na 2.0; não volte a escrever sem acento.
