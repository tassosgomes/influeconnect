# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

PWA responsiva, pensada primeiro para o celular. Um app nativo em .NET MAUI vem depois e consome a
mesma API; o design system precisa servir aos dois.

## Users

- **Anunciante:** dono de pequeno negócio, loja, marca ou profissional autônomo (PJ ou pessoa
  física), sem agência e sem equipe de marketing. Usa o celular entre uma tarefa e outra do
  negócio. Quer encontrar em minutos criadores verificados do seu nicho e da sua região e falar com
  eles. Paga para contatar (Passe do Anunciante ou créditos por contato).
- **Criador:** influenciador nano (1 mil a 10 mil seguidores) ou micro (10 mil a 100 mil) no
  Instagram e/ou TikTok, maior de 18 anos. Quer ser encontrado e fechar publicidades pagas. Usa a
  plataforma de graça, montando uma vitrine com redes, região, nicho, pacotes e mídia kit.
- **Administrador:** os três sócios que operam a plataforma. Verificam perfis, gerem contas e
  acompanham passes, créditos e receita, num computador, com segundo fator obrigatório.

## Product Purpose

Plataforma de encontro de partes entre pequenos negócios e criadores nano e micro. O criador monta
uma vitrine verificada; o anunciante busca, filtra e contata. Preço final, entrega e pagamento são
combinados direto entre as partes, fora da plataforma (etapa 1, modelo B).

Sucesso do MVP: número de **contratações confirmadas** registradas na plataforma (meta numérica em
aberto, OD2). Lançamento piloto no Rio de Janeiro/RJ, cadastro aberto em todo o Brasil.

## Positioning

Vitrine verificada de criadores pequenos, feita para quem nunca contratou um influenciador. A
plataforma confere o perfil e os seguidores do criador (manualmente no MVP) e só aceita nano e
micro, então o anunciante pequeno encontra gente com cachê no alcance dele e números conferidos, em
vez de garimpar perfil a perfil por direct e WhatsApp.

## Operating Context

- Jornada do anunciante: cadastro → perfil (segmento e região alvo) → busca e filtros (região,
  nicho, rede, faixa de seguidores, preço) → vitrine do criador → compra de passe ou crédito
  (telas hospedadas pelo Stripe) → conversa dentro da plataforma → confirmação da contratação.
- Jornada do criador: cadastro → vitrine (redes, região, nicho, pacotes com preço de referência,
  mídia kit) → verificação manual → conversas → confirmação da contratação.
- Área administrativa: contas (consultar, suspender, reativar com motivo), fila de verificação,
  passes, créditos e receita.
- Primeira entrega com telas especificadas: CAP-001 Cadastro e acesso
  (`work/cap-001-cadastro-acesso/prd.md`, `techspec.md`). Rotas: `/cadastro`, `/entrar`,
  `/entrar/segundo-fator`, `/confirmar-email`, `/esqueci-senha`, `/redefinir-senha`,
  `/termos/[versao]`, `/termos/aceitar`, `/anunciante/perfil`, `/criador/boas-vindas`,
  `/admin/contas`, `/admin/contas/[id]`.

## Capabilities and Constraints

- MVP: CAP-001 cadastro e acesso, CAP-002 vitrine do criador, CAP-003 verificação manual, CAP-004
  busca e vitrine pública, CAP-005 passe e créditos, CAP-006 contato e conversa, CAP-007
  contratação confirmada (`docs/product/capabilities.md`).
- Fase 2: mural de campanhas, avaliações, destaque pago, plano Pro, indicação, verificação
  automática. Fase 3 (Contratação Protegida): escrow, split, KYC, disputa, carteira. O design system
  não pode impedir essas fases, mas não as desenha agora.
- Mercado só Brasil: pt-BR, BRL.
- Um papel por conta (Anunciante, Criador ou Administrador).
- Pagamento só em telas hospedadas pelo Stripe; o produto nunca mostra campos de cartão.
- Segmentos de anunciante em lista fechada, sem categorias proibidas (apostas, álcool, adulto,
  saúde com alegação terapêutica).
- Termos de uso deixam claro que a plataforma não intermedia negócio nem pagamento.
- Conteúdo patrocinado precisa ser identificado como publicidade (#publi, guia CONAR 2026).
- Terminologia canônica: Anunciante, Criador, Vitrine, Pacote, Mídia kit, Perfil verificado,
  Contato, Passe do Anunciante, Crédito de contato, Contratação confirmada, Segmento (anunciante),
  Nicho (criador), Região alvo.
- Em aberto: preços de passe e créditos (OD3), forma de confirmar contratação (OD7), texto jurídico
  dos termos (OD8).

## Brand Commitments

- Nome: **InflueConnect**. Não há logotipo, símbolo nem fonte de marca; qualquer marca criada no
  design system é provisória.
- O protótipo do Gemini Canvas (paleta laranja/âmbar, estilo editorial) é apenas referência de
  jornada. A identidade visual é livre (decisão de 2026-12-05).
- Linguagem: português do Brasil claro, sem jargão de marketing, tratando a pessoa por "você".

## Evidence on Hand

- Nenhum depoimento, cliente, caso, número de uso ou imprensa. Nada disso pode ser inventado em
  telas ou materiais.
- Nenhuma foto real de criador; imagens de criadores em comps são ilustrativas e precisam ser
  marcadas como tal.

## Product Principles

1. **Confiança se mostra, não se promete.** O selo de verificado e os números conferidos são o
   valor central; nunca aparecem onde a verificação não aconteceu.
2. **Pequeno é o público, não o produto.** Anunciante e criador são pequenos, mas merecem uma
   ferramenta séria, sem infantilizar nem enfeitar.
3. **Celular primeiro, poucas etapas.** Cada tela tem uma tarefa; cadastro e contato acontecem no
   intervalo do trabalho.
4. **Clareza de responsabilidade.** A pessoa sempre sabe que o negócio é fechado entre as partes e
   o que a plataforma faz e não faz.
5. **Dados mínimos.** Pede-se só o necessário (LGPD), e a interface não revela se um e-mail tem
   conta.

## Accessibility & Inclusion

- Formulários navegáveis por teclado, com rótulos e mensagens de erro ligadas aos campos (PRD
  CAP-001).
- Alvo: WCAG 2.2 AA, incluindo contraste e alvos de toque adequados ao uso no celular.
