---
version: 1
slug: "web-src-app-cadastro-page-tsx"
primary_target: "web/src/app/cadastro/page.tsx"
related_targets: []
---

# Superfície: design system + /cadastro (CAP-001)

**Modo:** Operate. Telas de tarefa no celular (PWA), área admin no desktop.
**Escopo:** biblioteca do design system no Figma (fundamentos, componentes) e as telas da CAP-001, a começar por `/cadastro`.
**Público e tarefa:** anunciante ou criador cria conta em uma tela, no intervalo do trabalho; admin gere contas com 2FA.
**Restrições:** caixas de maioridade e termos separadas e nunca pré-marcadas; erros não revelam se o e-mail existe; teclado e rótulos ligados aos campos; pt-BR.
**Caminho de build:** code-led (Operate). O `buildPath: comp` de `.impeccable/config.json` vale só para superfícies Persuade/Experience (resposta do usuário em 2026-12-05).
**Pendências:** marca provisória (sem logotipo); preços de passe e créditos (OD3).

## Direction contract

THESIS: Uma ferramenta acolhedora para quem nunca contratou um influenciador: cards macios num fundo quente, rótulos que soam como gente, e a única cor viva na tela é sempre algo que dá para tocar. Recusa o gradiente roxo-rosa e o card central com abas da categoria.

OWN-WORLD: Fundo damasco claro, cards brancos de raio grande, bordas areia. Laranja-urucum só em ação (botão, aba ativa, foco, link); ação desabilitada perde a cor. Verde-conferido só onde a plataforma verificou algo. Nunito em todo o sistema; números com algarismos tabulares. Ícones de traço arredondado.

STORY: A pessoa entende que há dois caminhos (divulgar ou ser contratado), escolhe o seu, entra com Google ou e-mail, declara maioridade e aceita os termos sabendo que o negócio é fechado entre as partes, e segue para o perfil ou a vitrine.

FIRST VIEWPORT: Celular 390×844. Marca no topo à esquerda; título "Crie sua conta" a 30px; duas cards de papel lado a lado (ícone, frase, papel), a escolhida contornada em urucum; card com "Continuar com Google", divisor e campos nome/e-mail/senha; botão primário fixo no alcance do polegar.

FORM: App de consumo acolhedor (challenger competitivo `digital-design-canon-warm-consumer-app-surface`, escolhido pelo usuário). seed:fa6300e8fa217122. Movimento-assinatura: o número conferido, contagem de seguidores em algarismos tabulares com o selo verde-conferido junto ao número verificado, nunca ao nome; sem verificação, mostra "declarado" em neutro. Disciplinas mantidas das cartas recusadas: métricas em segmentos rotulados e tabulares; comparação sempre na mesma escala; vocabulário de estados nomeado (em verificação, verificado, e-mail pendente, suspensa); resultados em células densas.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
