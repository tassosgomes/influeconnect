---
name: InflueConnect
description: Vitrine verificada de criadores pequenos, feita para quem nunca contratou um influenciador.
colors:
  damasco-100: "#FBF1E6"
  damasco-200: "#F5E4D2"
  damasco-300: "#EADCCD"
  branco: "#FFFFFF"
  urucum-50: "#FFF0E8"
  urucum-500: "#F2551D"
  urucum-600: "#D2410C"
  urucum-700: "#B5360A"
  urucum-800: "#9A2E08"
  conferido-50: "#E7F5EF"
  conferido-600: "#0F7A5F"
  conferido-700: "#0B6650"
  tinta-900: "#2A211C"
  tinta-700: "#5C4F47"
  tinta-500: "#7A6C63"
  tinta-400: "#9C8D82"
  tinta-200: "#E9DED3"
  tinta-100: "#F1E8DF"
  vermelho-50: "#FDECEA"
  vermelho-600: "#C0352B"
  vermelho-700: "#A22A21"
  ambar-50: "#FFF4D6"
  ambar-700: "#8A5A00"
  azul-50: "#EAF0FB"
  azul-600: "#2F5BA8"
typography:
  display:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "40px"
    fontWeight: 800
    lineHeight: "46px"
    letterSpacing: "-0.02em"
  titulo-g:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "30px"
    fontWeight: 800
    lineHeight: "36px"
    letterSpacing: "-0.015em"
  titulo-m:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "24px"
    fontWeight: 700
    lineHeight: "30px"
    letterSpacing: "-0.01em"
  titulo-p:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "20px"
    fontWeight: 700
    lineHeight: "26px"
    letterSpacing: "-0.005em"
  corpo-g:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "17px"
    fontWeight: 400
    lineHeight: "26px"
  corpo-m:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "15px"
    fontWeight: 400
    lineHeight: "22px"
  corpo-m-forte:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "15px"
    fontWeight: 700
    lineHeight: "22px"
  rotulo:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "14px"
    fontWeight: 600
    lineHeight: "20px"
  legenda:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "13px"
    fontWeight: 400
    lineHeight: "18px"
  legenda-forte:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "13px"
    fontWeight: 700
    lineHeight: "18px"
  botao:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "16px"
    fontWeight: 700
    lineHeight: "20px"
  numero-g:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "28px"
    fontWeight: 800
    lineHeight: "32px"
    letterSpacing: "-0.01em"
    fontFeature: "\"tnum\" 1"
  numero-m:
    fontFamily: "Nunito, ui-rounded, system-ui, sans-serif"
    fontSize: "17px"
    fontWeight: 700
    lineHeight: "22px"
    fontFeature: "\"tnum\" 1"
rounded:
  sm: "8px"
  md: "12px"
  lg: "16px"
  xl: "24px"
  full: "999px"
spacing:
  "1": "4px"
  "2": "8px"
  "3": "12px"
  "4": "16px"
  "5": "20px"
  "6": "24px"
  "8": "32px"
  "10": "40px"
  "12": "48px"
  "16": "64px"
components:
  button-primary:
    backgroundColor: "{colors.urucum-600}"
    textColor: "{colors.branco}"
    typography: "{typography.botao}"
    rounded: "{rounded.lg}"
    height: "52px"
    padding: "0 24px"
  button-primary-hover:
    backgroundColor: "{colors.urucum-700}"
  button-primary-pressed:
    backgroundColor: "{colors.urucum-800}"
  button-secondary:
    backgroundColor: "{colors.damasco-200}"
    textColor: "{colors.tinta-900}"
    typography: "{typography.botao}"
    rounded: "{rounded.lg}"
    height: "52px"
    padding: "0 24px"
  button-secondary-pressed:
    backgroundColor: "{colors.damasco-300}"
  button-ghost:
    textColor: "{colors.urucum-700}"
    typography: "{typography.botao}"
    rounded: "{rounded.lg}"
    height: "52px"
    padding: "0 24px"
  button-ghost-pressed:
    backgroundColor: "{colors.damasco-200}"
  button-danger:
    backgroundColor: "{colors.vermelho-600}"
    textColor: "{colors.branco}"
    typography: "{typography.botao}"
    rounded: "{rounded.lg}"
    height: "52px"
    padding: "0 24px"
  button-danger-pressed:
    backgroundColor: "{colors.vermelho-700}"
  button-disabled:
    backgroundColor: "{colors.tinta-100}"
    textColor: "{colors.tinta-400}"
  button-compact:
    height: "44px"
    rounded: "{rounded.lg}"
    padding: "0 16px"
  button-google:
    backgroundColor: "{colors.branco}"
    textColor: "{colors.tinta-900}"
    typography: "{typography.botao}"
    rounded: "{rounded.lg}"
    height: "52px"
  input:
    backgroundColor: "{colors.branco}"
    textColor: "{colors.tinta-900}"
    typography: "{typography.corpo-g}"
    rounded: "{rounded.md}"
    height: "52px"
    padding: "0 16px"
  input-disabled:
    backgroundColor: "{colors.tinta-100}"
    textColor: "{colors.tinta-400}"
  card:
    backgroundColor: "{colors.branco}"
    rounded: "{rounded.xl}"
    padding: "16px"
  card-papel:
    backgroundColor: "{colors.branco}"
    textColor: "{colors.tinta-900}"
    typography: "{typography.corpo-m-forte}"
    rounded: "{rounded.xl}"
    padding: "16px"
  aviso-info:
    backgroundColor: "{colors.azul-50}"
    textColor: "{colors.tinta-700}"
    rounded: "{rounded.lg}"
    padding: "16px"
  aviso-atencao:
    backgroundColor: "{colors.ambar-50}"
    textColor: "{colors.tinta-700}"
    rounded: "{rounded.lg}"
    padding: "16px"
  aviso-erro:
    backgroundColor: "{colors.vermelho-50}"
    textColor: "{colors.tinta-700}"
    rounded: "{rounded.lg}"
    padding: "16px"
  aviso-neutro:
    backgroundColor: "{colors.damasco-200}"
    textColor: "{colors.tinta-700}"
    rounded: "{rounded.lg}"
    padding: "16px"
  selo-verificado:
    backgroundColor: "{colors.conferido-50}"
    textColor: "{colors.conferido-700}"
    typography: "{typography.legenda-forte}"
    rounded: "{rounded.full}"
    height: "28px"
    padding: "0 12px 0 8px"
  selo-neutro:
    backgroundColor: "{colors.damasco-200}"
    textColor: "{colors.tinta-900}"
    typography: "{typography.legenda-forte}"
    rounded: "{rounded.full}"
    height: "28px"
    padding: "0 12px 0 8px"
  selo-suspensa:
    backgroundColor: "{colors.vermelho-50}"
    textColor: "{colors.vermelho-600}"
    typography: "{typography.legenda-forte}"
    rounded: "{rounded.full}"
    height: "28px"
    padding: "0 12px 0 8px"
  metrica-conferida:
    textColor: "{colors.tinta-900}"
    typography: "{typography.numero-g}"
  opcao:
    textColor: "{colors.tinta-900}"
    typography: "{typography.corpo-m}"
    rounded: "{rounded.sm}"
    height: "44px"
    padding: "0 12px"
  opcao-destaque:
    backgroundColor: "{colors.damasco-200}"
  opcao-selecionada:
    backgroundColor: "{colors.urucum-50}"
    typography: "{typography.corpo-m-forte}"
  lista-opcoes:
    backgroundColor: "{colors.branco}"
    rounded: "{rounded.md}"
    padding: "4px"
  item-etapa:
    textColor: "{colors.tinta-900}"
    typography: "{typography.corpo-m-forte}"
    height: "64px"
    padding: "12px 4px"
  chip-nicho:
    backgroundColor: "{colors.branco}"
    textColor: "{colors.tinta-900}"
    typography: "{typography.corpo-m}"
    rounded: "{rounded.full}"
    height: "44px"
    padding: "0 16px"
  chip-nicho-escolhido:
    backgroundColor: "{colors.urucum-50}"
    typography: "{typography.corpo-m-forte}"
  item-navegacao-ativo:
    backgroundColor: "{colors.urucum-50}"
    textColor: "{colors.tinta-900}"
    typography: "{typography.corpo-m-forte}"
    rounded: "{rounded.md}"
    height: "44px"
---

# Design System: InflueConnect

## Overview

**Creative North Star: "O balcão conferido"**

Um app de consumo acolhedor para gente que toca o próprio negócio pelo celular. Fundo damasco claro, cards brancos de canto macio, bordas cor de areia e Nunito em todo lugar: a tela soa como um balcão de bairro bem cuidado, não como um painel de agência. A calma é deliberada; quase tudo na tela é neutro e quente, e por isso as duas cores com trabalho fixo se leem na hora.

Duas cores carregam significado e não aparecem em nenhum outro papel. Urucum é sempre algo que dá para tocar. Verde-conferido é sempre algo que a plataforma verificou. O movimento-assinatura, a **Métrica conferida**, junta as duas disciplinas: o número de seguidores em algarismos tabulares com o selo verde grudado ao número, nunca ao nome; sem verificação, o mesmo número vem acompanhado de "declarado" em neutro.

A densidade é de app: uma tarefa por tela no celular (frame de referência 390×844), ação primária fixa no alcance do polegar; no desktop administrativo (1440×900), a mesma linguagem ganha barra lateral e listas densas em linhas. O sistema é claro (modo único "Claro"); o tema escuro não foi desenhado e não deve ser improvisado. Recusa-se o gradiente roxo-rosa e o card central com abas típicos da categoria.

**Key Characteristics:**
- Fundo damasco quente, cards brancos de raio grande (24px), bordas areia.
- Urucum só em ação; verde-conferido só em verificação.
- Nunito do título à legenda; números sempre tabulares.
- Sombras macias e difusas, só em cards, barras fixas e diálogos.
- Ícones Lucide de traço arredondado de 2px.
- Rótulos que soam como gente ("Quero divulgar meu negócio", não "Tipo de conta: PJ").

## Colors

Uma paleta neutra e quente (damasco e tinta marrom-escura) com dois acentos de função exclusiva e uma família de estados contida.

Em código, cada papel é uma variável semântica `var(--color-<grupo>-<nome>)` (por exemplo `--color-bg-action`); as primitivas abaixo ficam por trás dos semânticos e não são usadas direto em componentes.

### Primary
- **Urucum** (urucum-600): `bg/action`, `border/selected`, `icon/action`. Botão primário, caixa marcada, card de papel escolhido, ícone do item ativo. Branco sobre urucum mede 4,66:1.
- **Urucum tostado** (urucum-700): `bg/action-hover` e `text/link`. Links e botões fantasma, "Reenviar e-mail", "Já tenho conta". Passa AA sobre damasco, branco e todos os fundos de aviso.
- **Urucum queimado** (urucum-800): `bg/action-pressed`.
- **Urucum vivo** (urucum-500): `border/focus`, só o anel de foco (3,45:1 sobre branco).
- **Urucum névoa** (urucum-50): `bg/action-subtle`, fundo do item de navegação ativo e da plaquinha de ícone do card de papel escolhido.

### Secondary
- **Verde-conferido** (conferido-600): `bg/verified`, `icon/verified`, `border/verified`. O selo junto ao número verificado.
- **Verde-conferido fundo** (conferido-700): `text/verified`, a linha de origem "Conferido pela InflueConnect em 28/11/2026".
- **Verde névoa** (conferido-50): `bg/verified-subtle`, fundo do selo Verificado.

### Tertiary
- **Estados.** Vermelho (vermelho-600 texto/borda/ícone de erro e botão Perigo; vermelho-700 pressionado; vermelho-50 fundo de erro e de Suspensa), âmbar (ambar-700 texto de atenção e "E-mail pendente"; ambar-50 fundo), azul (azul-600 texto de informação e "Em verificação"; azul-50 fundo). Estados só aparecem em avisos, selos e mensagens de campo.

### Neutral
- **Damasco** (damasco-100): `bg/ground`, o fundo de toda tela.
- **Areia funda** (damasco-200): `bg/sunken` e `bg/secondary`. Área rebaixada, cabeçalho de tabela, botão secundário, selo neutro, aviso neutro.
- **Areia escura** (damasco-300): `bg/secondary-pressed`.
- **Branco** (branco): `bg/card` e `bg/field`. Cards, campos, barras, barra lateral.
- **Tinta** (tinta-900): `text/primary`, `icon/strong`, `bg/inverse` (raro, avisos sobre foto).
- **Tinta média** (tinta-700): `text/secondary`, `icon/default`. Apoio e legendas.
- **Tinta suave** (tinta-500): `text/placeholder` (5,06:1 sobre branco).
- **Tinta clara** (tinta-400): `border/strong` (3,21:1, borda de campo), `text/disabled`, `icon/disabled`.
- **Areia de borda** (tinta-200): `border/default`, divisórias e bordas de card.
- **Areia desabilitada** (tinta-100): `bg/disabled`.

### Named Rules
**The Urucum Toca Rule.** Urucum só aparece em algo que dá para tocar: botão primário, link, aba ou item ativo, caixa marcada, foco. Nunca em títulos, ilustrações, fundos decorativos ou no logotipo. Ação desabilitada perde a cor.

**The Verde É Prova Rule.** Verde-conferido só onde a plataforma verificou algo (seguidores, perfil). Sucesso genérico, conta ativa ou e-mail confirmado não usam verde.

## Typography

**Display Font:** Nunito (com ui-rounded, system-ui, sans-serif)
**Body Font:** Nunito
**Label/Mono Font:** Nunito, com `font-variant-numeric: tabular-nums` nos números

**Character:** Uma única família arredondada em pesos de 400 a 800 faz todo o trabalho; a hierarquia vem de peso e tamanho, com títulos ExtraBold de tracking levemente fechado e corpo Regular confortável.

### Hierarchy
- **Display** (800, 40px/46px, -0.02em): título de capa e telas de desktop amplas.
- **Título G** (800, 30px/36px, -0.015em): título da tela no celular ("Crie sua conta", "Contas").
- **Título M** (700, 24px/30px, -0.01em): título de card ou de diálogo ("Digite o código").
- **Título P** (700, 20px/26px, -0.005em): título de card secundário e da barra superior com Voltar.
- **Corpo G** (400, 17px/26px): texto de abertura sob o título e valor digitado nos campos.
- **Corpo M** (400, 15px/22px) e **Corpo M forte** (700): corpo de aviso, células de tabela, frase do card de papel.
- **Rótulo** (600, 14px/20px): rótulo de campo, cabeçalho de grupo.
- **Legenda** (400, 13px/18px) e **Legenda forte** (700): ajuda de campo, mensagem de erro, selos, cabeçalho de tabela.
- **Botão** (700, 16px/20px): todo texto de botão, sem caixa-alta.
- **Número G** (800, 28px/32px, -0.01em, tabular) e **Número M** (700, 17px/22px, tabular): seguidores, preços em R$, datas e dígitos do código.

### Named Rules
**The Algarismo Tabular Rule.** Toda métrica, preço, data e código usa `font-variant-numeric: tabular-nums` em código. O arquivo Figma não consegue aplicar isso pela API; a obrigação é da implementação.

**The Rótulo Humano Rule.** Rótulos e botões falam como gente e tratam por "você"; nada de caixa-alta, sobrelinhas ou rótulos técnicos acima de títulos.

## Layout

Grade em passos de 4px (`var(--space-N)`: 4, 8, 12, 16, 20, 24, 32, 40, 48, 64). No celular (390 de largura) a tela tem margem lateral de 20px, cards com 16px de padding interno e 24px entre blocos; o título fica a 30px logo abaixo da barra superior, e a ação primária vive numa barra de ação branca fixa no rodapé, com uma legenda de contexto acima do botão. No desktop administrativo, uma barra lateral branca de 264px com o logotipo e os itens de navegação, e conteúdo sobre damasco com margem de 48px; tarefas de foco único (segundo fator) usam um card central de 440px com padding de 32px.

Um card agrupa uma tarefa ou uma informação; card dentro de card não existe. Listas densas usam linhas com divisória, não cards empilhados. Comparações (antes/depois, declarado/conferido) ficam na mesma escala e alinhadas à direita.

**The Polegar Primeiro Rule.** A ação primária fica em barra fixa no rodapé, com 52px de altura; todo alvo de toque tem 44px ou mais.

## Elevation & Depth

Profundidade por camadas tonais (damasco → branco) reforçada por sombras macias em tinta translúcida, sempre com deslocamento e desfoque. Não há sombras duras nem contornos pesados; a borda areia faz o resto.

### Shadow Vocabulary
- **Sombra/card** (`box-shadow: 0 1px 3px 0 rgba(42,33,28,.05), 0 8px 24px -4px rgba(42,33,28,.06)`): cards sobre o fundo damasco.
- **Sombra/barra fixa** (`box-shadow: 0 -6px 20px 0 rgba(42,33,28,.08)`): barra de ação fixa no rodapé, projetando para cima.
- **Sombra/diálogo** (`box-shadow: 0 16px 48px -8px rgba(42,33,28,.18)`): diálogos modais.

### Named Rules
**The Sombra Só Onde Flutua Rule.** Sombra só em card, barra fixa e diálogo. Botões, campos, selos e avisos são planos.

## Shapes

Cantos macios em quatro degraus com papel fixo: 8px para opções de lista, 12px para campos, lista de opções e plaquinhas de ícone, 16px para botões e avisos, 24px para cards, inclusive o card de papel; selos de estado e pílulas usam raio total. Bordas em areia (`border/default`) nos cards e de 1,5px em tinta clara (`border/strong`) nos campos; seleção e foco engrossam e trocam a cor, nunca a forma. Ícones Lucide (ISC) com traço de 2px de ponta arredondada, a 20px; marcas Instagram e TikTok (Simple Icons) em tinta, e o G do Google nas cores oficiais, fora do sistema de cor por desenho. Nenhum raster é entregue pelo sistema.

## Components

### Buttons
Firmes e macios: altura generosa, cantos de 16px, texto Bold sem caixa-alta.
- **Shape:** cantos macios (16px); 52px de altura no padrão, 44px no compacto.
- **Primary:** urucum com texto branco; hover urucum tostado, pressionado urucum queimado.
- **Secondary:** areia funda com texto em tinta; pressionado areia escura.
- **Ghost:** sem fundo, texto em urucum tostado; pressionado ganha fundo areia.
- **Perigo:** vermelho com texto branco; pressionado vermelho escuro. Só para ações destrutivas (suspender conta).
- **Desabilitado:** todas as variantes viram areia desabilitada com texto em tinta clara; a cor sai.
- **Carregando:** mantém a cor da variante, troca o rótulo por spinner Lucide e "Aguarde…".
- **Focus:** anel duplo sem desfoque, 2px de folga branca dentro de um anel urucum vivo de 5px (`box-shadow: 0 0 0 2px #FFFFFF, 0 0 0 5px #F2551D`).
- **Botão Google:** branco com borda tinta clara, G oficial e "Continuar com Google" em tinta.

### Chips
- **Selo de estado:** pílula com ícone Lucide e Legenda forte. Verificado (verde névoa, texto verde), Em verificação (azul), E-mail pendente (âmbar), Suspensa (vermelho), Ativa e Declarado (areia, texto em tinta).

- **Chip de escolha:** pílula de 44px com borda tinta clara de 1,5px, para nichos e faixas etárias. Escolhido ganha fundo urucum névoa, borda urucum de 2px, check e Corpo M forte; o nicho principal traz a palavra "principal". Com o limite atingido, os outros ficam desabilitados e um texto explica como trocar.

### Cards / Containers
- **Corner Style:** 24px.
- **Background:** branco sobre damasco.
- **Shadow Strategy:** Sombra/card (ver Elevation & Depth).
- **Border:** areia de borda (`border/default`) quando precisa de contorno; nunca borda forte.
- **Internal Padding:** 16px no celular, 32px no desktop.
- **Card de papel:** card selecionável (24px de canto, borda areia de 1,5px) com plaquinha de ícone, frase em Corpo M forte e papel em Legenda; escolhido ganha borda urucum de 2px, plaquinha urucum névoa e marca circular preenchida.

### Inputs / Fields
- **Style:** branco, borda 1,5px tinta clara, cantos de 12px, 52px de altura, rótulo em Rótulo acima e ajuda em Legenda abaixo. Seleção usa chevron Lucide; código TOTP usa seis células com dígitos em Número G.
- **Focus:** a borda passa a urucum (`border/selected`), com 2px.
- **Error / Disabled:** erro troca a borda para vermelho e põe ícone de alerta com a mensagem em vermelho sob o campo, dizendo o problema e a saída; desabilitado vira areia desabilitada com texto e ícone em tinta clara.
- **Lista de opções (desktop):** abre 4px abaixo do campo, com a largura dele; branca, cantos de 12px, borda areia e Sombra/card. O campo aberto fica com a borda de foco e o chevron aponta para cima. No celular, usar a lista nativa do sistema.
- **Opção:** 44px, cantos de 8px. Destaque (mouse ou setas do teclado) em areia funda; selecionada em urucum névoa, com Corpo M forte e check urucum. Setas movem o destaque, Enter seleciona, Esc fecha.
- **Caixa de seleção:** 24px, cantos macios; marcada é urucum com check branco.

- **Foto de perfil:** miniatura redonda de 96px com botão secundário compacto e os limites em Legenda. No erro, ícone de alerta e mensagem dizendo qual limite falhou; se já havia foto, ela continua.

### Listas em linha
Sempre linhas com divisória areia reta dentro de um card, nunca card dentro de card.
- **Item de etapa:** linha inteira tocável de 64px, com marca circular, título em Corpo M forte, resumo em Legenda e chevron. Pronta usa check branco sobre tinta, não verde; falta usa círculo com borda forte; opcional, borda areia.
- **Pacote:** título em Corpo M forte, preço em Número M à direita, descrição em Corpo M e rede em Legenda. Pausado perde força e diz "Pausado, fora da vitrine". Junto da lista, sempre "Valor de referência, combinado direto com o criador".
- **Trabalho:** ícone da rede, título e link. Na vitrine, o link abre a publicação original.
- **Menu de ações:** abre no botão de três pontos (alvo de 44px) e usa as Opções da lista. Reordenar é feito por "Mover para cima" e "Mover para baixo", sem depender de arrastar; o movimento que não se aplica fica desabilitado.

### Navigation
- **Barra superior:** variante Marca (logotipo à esquerda, link fantasma à direita) e variante Voltar (seta Lucide e título em Título P).
- **Item de navegação (desktop):** 44px, ícone e texto em tinta; ativo ganha fundo urucum névoa e ícone urucum.
- **Barra de ação:** branca, fixa no rodapé, com Sombra/barra fixa e legenda centralizada acima do botão primário.
- **Linha de tabela:** 64px, divisória areia, cabeçalho em areia funda com Legenda forte, chevron à direita. Hover em damasco; foco de teclado com anel urucum vivo (`border/focus`) de 3px por dentro da linha e cantos de 8px, sem mudar a altura.

### Métrica conferida
O componente-assinatura. Ícone da rede e "Seguidores no Instagram" em Corpo M secundário; abaixo, o número em Número G tabular. Conferido: selo verde de check colado ao número e a linha de origem "Conferido pela InflueConnect em [data]" em Legenda verde. Declarado: mesmo número sem selo, com "Declarado pelo criador, ainda não conferido" em Legenda neutra. Variante compacta em linha: ícone da rede, número em Número M e o selo verde ou a palavra "declarado" em Legenda neutra.

### Logotipo
Provisório: a palavra "InflueConnect" em Nunito ExtraBold, tinta. Não é identidade definitiva e não deve virar símbolo nem ganhar urucum.

## Do's and Don'ts

### Do:
- **Do** reservar urucum (`bg/action`, `text/link`, `border/focus`) para o que dá para tocar, e tirar a cor da ação desabilitada.
- **Do** colar o selo verde ao número verificado e mostrar "declarado" em neutro quando não houve verificação.
- **Do** usar `font-variant-numeric: tabular-nums` em todo número, preço, data e código.
- **Do** manter a ação primária em barra fixa no rodapé, com 52px, e alvos de toque de 44px ou mais.
- **Do** usar o anel de foco duplo (2px branco dentro de 5px urucum vivo) em botões, cards de papel e caixas de seleção. Campos usam a borda urucum de 2px e a linha de tabela usa o anel interno de 3px.
- **Do** usar linhas com divisória para listas densas e comparar valores sempre na mesma escala.

- **Do** oferecer botões para tudo que também se faz arrastando (mover foto, reordenar).

### Don't:
- **Don't** usar urucum em títulos, ilustrações, fundos decorativos ou no logotipo.
- **Don't** usar verde-conferido para sucesso genérico, etapa pronta, conta ativa ou e-mail confirmado.
- **Don't** pôr o selo de verificado junto ao nome da pessoa.
- **Don't** colocar card dentro de card.
- **Don't** usar o gradiente roxo-rosa ou o card central com abas típicos da categoria.
- **Don't** usar sombra em botões, campos, selos ou avisos, nem sombras duras deslocadas.
- **Don't** improvisar tema escuro; o sistema só tem o modo Claro.
