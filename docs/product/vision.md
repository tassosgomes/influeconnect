---
tsg_artifact: vision
product: influeconnect
version: 1.0
status: approved
updated: 2026-12-05
sources:
---

# Vision Document — InflueConnect

> **Raiz do fluxo.** Âncora de contexto para Domain Map, baseline, backlog, domain docs e PRDs. Não
> nomeia domínios, serviços nem tecnologia além de restrições já existentes.

---

## 1. Visão Geral do Sistema (System Overview)

### Problema de Negócio

Pequenos negócios querem divulgar seus produtos e serviços com quem tem influência real sobre o
público, mas não têm como encontrar, avaliar e contatar criadores de conteúdo de pequeno porte: a
busca é manual (perfil a perfil, direct, WhatsApp), não há como saber se o número de seguidores é
verdadeiro e os cachês de criadores grandes estão fora do orçamento.

Do outro lado, criadores nano e micro (com audiência pequena, mas engajada) não têm vitrine para
serem encontrados por anunciantes e dificilmente fecham publicidades pagas.

### Solução Proposta

Uma plataforma de **encontro de partes**: criadores nano e micro montam gratuitamente uma vitrine
verificada (redes, seguidores, região, nicho, pacotes de serviço e mídia kit) e anunciantes buscam,
filtram e contatam esses criadores. O negócio — preço final, entrega e pagamento — é fechado
diretamente entre as partes, fora da plataforma.

**Modelo de negócio (decisão de 2026-12-05).** O produto segue um caminho híbrido em duas etapas:

1. **Etapa 1 — Encontro de partes (modelo B).** A plataforma não intermedia o pagamento entre
   anunciante e criador. A receita vem de:
   - **Anunciante:** *Passe do Anunciante* (assinatura) **ou** *créditos por contato* (avulso),
     à escolha do anunciante. Navegar e ver perfis é gratuito; paga-se para contatar.
   - **Criador:** cadastro gratuito; receita opcional via *destaque pago* e *plano Pro*.
2. **Etapa 2 — Contratação Protegida (modelo A).** Quando a receita mensal da etapa 1 sustentar a
   operação que o modelo A exige (suporte, mediação, KYC, gateway com split e retenção), a
   plataforma passa a oferecer, de forma opcional, a contratação com pagamento retido até a entrega
   e repasse automático ao criador, cobrando taxa sobre essa modalidade. O gatilho é receita mensal;
   o valor está em aberto (OD1).

A etapa 1 não pode fechar a porta para a etapa 2: as capacidades da etapa 2 estão registradas
abaixo com fase "Posterior".

### Público-Alvo (Target Audience)

| Perfil (Role) | Descrição | Necessidade Principal |
|---|---|---|
| Anunciante | Pequeno negócio, loja ou marca (PJ ou profissional autônomo) que quer divulgar produto ou serviço | Encontrar rapidamente criadores verificados do nicho e da região desejados e contatá-los |
| Criador (influenciador nano/micro) | Pessoa com audiência pequena e engajada no Instagram e/ou TikTok | Ser encontrado por anunciantes e fechar publicidades pagas |
| Administrador da plataforma | Sócios que operam o InflueConnect | Verificar perfis, gerir usuários e acompanhar assinaturas, créditos e receita |

Agências como público próprio: ponto aberto (OD9).

### Contexto de Entrada

- [ ] Discovery com cliente
- [ ] Modernização de sistema legado
- [x] Ideia nova (greenfield)

> Existe um **protótipo de referência** gerado no Gemini Canvas (um único `app.html`, com dados
> simulados no navegador e sem backend), construído antes da decisão pelo modelo B. Ele serve como
> referência de jornada, telas e identidade visual (paleta laranja/âmbar, estilo editorial). Não é
> código a preservar, e boa parte das funcionalidades dele pertence à etapa 2 (escrow, split,
> carteira, disputa).

---

## 2. Capacidades de Negócio

> O que o sistema precisa permitir, em linguagem de negócio. A numeração `CNN` é estável: o backlog
> rastreia cada `CAP-XXX` até ela. Não agrupe por domínio — a decomposição é do Domain Map.

| ID | Capacidade | Público | Valor | Fase pretendida |
|---|---|---|---|---|
| C01 | Cadastrar-se como anunciante, informando segmento e região alvo das divulgações | Anunciante | Entrar na plataforma e receber sugestões aderentes | MVP |
| C02 | Cadastrar-se como criador, informando redes (Instagram, TikTok), região de atuação e nicho | Criador | Ter presença na vitrine | MVP |
| C03 | Verificar o perfil e o número de seguidores do criador (manual no MVP) | Administrador, Criador | Métricas confiáveis; combate a perfis falsos | MVP |
| C04 | Montar a vitrine do criador: pacotes de serviço com preço de referência e mídia kit (exemplos de trabalhos, público) | Criador | Mostrar o que oferece e por quanto | MVP |
| C05 | Buscar e filtrar criadores por região, nicho, rede, faixa de seguidores e preço, com ordenação por relevância e alcance | Anunciante | Encontrar o criador certo em minutos | MVP |
| C06 | Contatar um criador e conversar com ele dentro da plataforma | Anunciante, Criador | Iniciar o negócio sem depender de canais externos | MVP |
| C07 | Comprar o Passe do Anunciante ou créditos por contato | Anunciante | Liberar contatos; gerar receita da plataforma | MVP |
| C08 | Aceitar os termos de uso, que declaram que a plataforma não intermedia o negócio nem o pagamento entre as partes | Anunciante, Criador | Clareza de responsabilidade; proteção jurídica da plataforma | MVP |
| C09 | Confirmar que uma contratação foi fechada entre anunciante e criador | Anunciante, Criador | Medir o sucesso do produto; base para avaliações | MVP |
| C10 | Administrar a plataforma: usuários, fila de verificação, passes, créditos e receita | Administrador | Operar e acompanhar o negócio | MVP |
| C11 | Publicar campanha aberta no mural e receber candidaturas de criadores | Anunciante, Criador | Fechar vários criadores de uma vez; trazer o anunciante de volta | Fase 2 |
| C12 | Avaliar a outra parte após contratação confirmada | Anunciante, Criador | Reputação e confiança sem intermediação | Fase 2 |
| C13 | Comprar destaque para aparecer antes e mais vezes nas buscas e sugestões | Criador | Mais visibilidade; receita da plataforma | Fase 2 |
| C14 | Assinar o plano Pro do criador (benefícios de vitrine e visibilidade) | Criador | Receita recorrente do lado do criador | Fase 2 |
| C15 | Indicar novos usuários e receber prêmio por indicação qualificada | Anunciante, Criador | Crescimento orgânico das duas pontas | Fase 2 |
| C16 | Verificar seguidores automaticamente pela conexão com as redes sociais | Criador | Escalar a verificação sem trabalho manual | Fase 2 |
| C17 | Negociar o valor de uma contratação por proposta e contraproposta formais | Anunciante, Criador | Fechar preço dentro da plataforma, vinculado ao pagamento | Posterior (Contratação Protegida) |
| C18 | Contratar com pagamento retido até a entrega e repasse automático ao criador, descontada a taxa da plataforma | Anunciante, Criador | Risco zero para as partes; receita por transação | Posterior (Contratação Protegida) |
| C19 | Comprovar a entrega da publicação e liberar o repasse | Criador, Anunciante | Encerrar a contratação protegida | Posterior (Contratação Protegida) |
| C20 | Abrir disputa e ter a contratação mediada pela plataforma | Anunciante, Criador, Administrador | Resolver descumprimento de briefing ou entrega | Posterior (Contratação Protegida) |
| C21 | Validar a identidade e os dados de recebimento do criador (KYC) | Criador, Administrador | Requisito para receber repasses | Posterior (Contratação Protegida) |
| C22 | Acompanhar saldo retido e disponível e sacar valores | Criador | Receber pelo trabalho | Posterior (Contratação Protegida) |
| C23 | Emitir comprovante da contratação protegida | Anunciante | Prestação de contas | Posterior (Contratação Protegida) |

**Ideias registradas sem fase** (vindas do protótipo; entram no backlog só se forem priorizadas):
permuta mais cachê (envio de produto ou experiência presencial), link rastreável de cliques por
contratação, estimativa de alcance/CPM para o anunciante, cupons promocionais, selo de entrega
rápida, contagem regressiva de prazo, notificações.

---

## 3. Primeiro Recorte de Entrega

> O menor conjunto de capacidades que entrega valor verificável. A ordem real de implementação é do
> backlog, que enxerga dependência entre capacidades; aqui fica a ambição de produto.

**Capacidades incluídas:** C01, C02, C03, C04, C05, C06, C07, C08, C09, C10

**Alcance:** produto disponível em todo o Brasil, com **lançamento piloto no Rio de Janeiro/RJ**
(onde se concentra a captação inicial de criadores e anunciantes).

**Critério de sucesso:** número de **contratações confirmadas** (C09) entre anunciantes e criadores.
A meta numérica e o período ainda não foram definidos (OD2).

**Fica para depois:**
- **Fase 2** (C11–C16): mural, avaliações, destaque, plano Pro, indicação e verificação automática.
  Enriquecem retenção e receita, mas não são necessárias para provar que anunciantes pagam para
  encontrar criadores.
- **Posterior — Contratação Protegida** (C17–C23): exige estrutura operacional e financeira que só
  se justifica com receita recorrente da etapa 1 (OD1).

---

## 4. Restrições Globais (Global Constraints)

> Restrições que se aplicam a **todo** o sistema, não a um domínio específico.

### Restrições Técnicas (Technical Constraints)

- **Custo de infraestrutura baixo:** restrição estratégica dos sócios.
- **Preferência declarada:** hospedagem na **Vercel**, aplicação em **Next.js** e **Stripe** para
  cobrar passes, créditos, destaques e plano Pro. É uma preferência, não um contrato existente: a
  confirmação e o detalhamento são do baseline arquitetural.
- **Integrações obrigatórias:** nenhuma no MVP (a verificação de seguidores é manual). A conexão com
  as APIs de Instagram e TikTok é da Fase 2 (C16).
- **Infraestrutura:** cloud gerenciada, conforme a preferência acima.
- **Autenticação:** sem restrição definida.

### Restrições de Negócio (Business Constraints)

- **Prazo:** não definido.
- **Orçamento:** não definido; a premissa é operar com custo baixo até haver receita.
- **Mercado:** apenas Brasil (moeda BRL, idioma português).
- **Dados legados:** não há.
- **Regulatório:** ver abaixo. O levantamento é preliminar, não é parecer jurídico, e precisa ser
  validado com assessoria jurídica antes do lançamento (OD8).

#### LGPD (Lei 13.709/2018)

- A plataforma é **controladora** dos dados pessoais de anunciantes e criadores (cadastro, contato,
  conversas, comprovações de verificação, pagamentos dos passes e créditos).
- Como startup em fase inicial, tende a se enquadrar como **agente de tratamento de pequeno porte**
  (Resolução CD/ANPD nº 2/2022). Nesse regime, a indicação de encarregado (DPO) é dispensada, salvo
  exceções da própria resolução, mas é obrigatório manter um **canal de comunicação com o titular**.
  O registro das operações de tratamento pode ser simplificado. Indicar um encarregado
  voluntariamente conta como boa prática de governança.
- O enquadramento como pequeno porte não é automático para todo agente: as exceções do art. 3º da
  resolução (por exemplo, tratamento de alto risco) precisam ser verificadas.
- A **Contratação Protegida** (etapa 2) amplia muito o tratamento: dados de identidade e bancários
  do KYC e dados financeiros de terceiros. A avaliação de LGPD precisa ser refeita antes dela.
- Criadores menores de idade trariam o regime de dados de crianças e adolescentes (art. 14). A idade
  mínima está em aberto (OD5).

#### CONAR — Guia de Marketing e Publicidade por Influenciadores Digitais

- A **nova edição** do guia foi publicada em 13/05/2026 e vigora desde 01/06/2026. Ela amplia o
  conceito de influenciador (avatares, personagens gerados por computador), cobre afiliados pagos
  por desempenho e mantém conteúdo feito com IA sob as mesmas regras éticas.
- **Identificação da publicidade:** o conteúdo patrocinado precisa ser sinalizado como publicidade
  (#publi), de modo que o caráter comercial fique claro para o consumidor.
- **Responsabilidade compartilhada:** a edição de 2026 trata a conformidade como responsabilidade de
  toda a cadeia (anunciante, agência e criador), não só do influenciador, e recomenda verificar o
  histórico de conformidade do criador antes de contratá-lo.
- **Temas sensíveis:** proteção de crianças e adolescentes e regras próprias para publicidade de
  **apostas e jogos de azar**.
- **Implicação para a plataforma:** o InflueConnect não é o anunciante, mas está na cadeia de
  contratação. A plataforma deve orientar a identificação de publicidade nos termos e nas jornadas
  de contato e contratação. A política para categorias sensíveis (apostas, por exemplo) está em
  aberto (OD6).

### Non-Goals do Sistema

- **Não publica conteúdo automaticamente** nas redes no lugar do criador.
- **Não intermedia o pagamento entre anunciante e criador na etapa 1.** A intermediação só existe na
  Contratação Protegida (fase Posterior).
- **Não atende criadores de grande porte** (macroinfluenciadores e celebridades). O foco é nano e
  micro.

---

## 5. Glossário de Negócio (Business Glossary)

> Termos do negócio com definição acordada.

| Termo | Definição | Observação |
|---|---|---|
| Anunciante | Negócio, loja, marca ou profissional que contrata criadores para divulgação | Também chamado de "marca" ou "contratante" no protótipo |
| Criador | Influenciador nano ou micro com perfil no Instagram e/ou TikTok, cadastrado para ser contratado | Também chamado de "influenciador" |
| Nano / Micro | Faixas de porte do criador por número de seguidores | Faixas exatas em aberto (OD4). Referência de mercado, a confirmar: nano ~1k–10k, micro ~10k–100k |
| Vitrine | Página pública do criador com redes, métricas verificadas, região, nicho, pacotes e mídia kit | — |
| Pacote | Serviço ofertado pelo criador com descrição e preço de referência (ex.: 1 Story, 1 Reels) | Na etapa 1 o preço é referência; o valor final é combinado entre as partes |
| Mídia kit | Exemplos de trabalhos anteriores e informações de público do criador | — |
| Perfil verificado | Criador cujo perfil e número de seguidores foram conferidos pela plataforma | Manual no MVP |
| Contato | Abertura de conversa de um anunciante com um criador | Ação liberada pelo Passe ou por crédito |
| Passe do Anunciante | Assinatura que libera contatos durante sua vigência | Preço e regras em aberto (OD3) |
| Crédito de contato | Unidade avulsa que libera um contato | Preço e regras em aberto (OD3) |
| Contratação confirmada | Registro, na plataforma, de que anunciante e criador fecharam negócio | Métrica de sucesso do MVP |
| Destaque | Visibilidade paga que coloca o criador antes e mais vezes nas buscas e sugestões | Fase 2 |
| Plano Pro do criador | Assinatura opcional do criador com benefícios de vitrine | Fase 2 |
| Mural de campanhas | Espaço onde o anunciante publica uma oportunidade aberta e criadores se candidatam | Fase 2 |
| Contratação Protegida | Modalidade opcional em que a plataforma retém o pagamento até a entrega e repassa ao criador | Fase Posterior (modelo A) |
| Escrow (retenção) | Retenção do valor pago até a comprovação da entrega | Contratação Protegida |
| Split | Divisão automática do pagamento entre a taxa da plataforma e o repasse ao criador | Contratação Protegida |
| Publi | Conteúdo publicitário que precisa ser identificado como tal (guia CONAR) | — |

---

## 6. Premissas e Riscos Globais (Assumptions & Risks)

### Premissas (Assumptions)

- Anunciantes pequenos aceitam pagar para encontrar e contatar criadores verificados, mesmo sem
  garantia de pagamento intermediado.
- Criadores nano e micro se cadastram gratuitamente se houver perspectiva de serem contratados.
- A verificação manual dá conta do volume do piloto no Rio de Janeiro.
- As partes aceitam registrar a contratação confirmada na plataforma (C09), ainda que o negócio seja
  fechado fora dela.
- A receita da etapa 1 pode financiar a operação da Contratação Protegida.

### Riscos Globais (Global Risks)

> Probabilidade e impacto são estimativas iniciais, a revisar com os sócios.

| Risco | Probabilidade | Impacto | Mitigação |
|---|---|---|---|
| Liquidez: marketplace de dois lados sem oferta ou demanda suficientes no início | Alta | Alto | Piloto concentrado no RJ; captação ativa de criadores antes de abrir para anunciantes |
| Retenção do anunciante: depois de achar "seu" criador, cancela o passe e segue fora da plataforma | Alta | Alto | Créditos avulsos para quem contrata pouco; mural de campanhas e descoberta de novos criadores (Fase 2) |
| Contratação confirmada sub-registrada: as partes fecham por fora e não registram, distorcendo a métrica de sucesso | Média | Alto | Incentivos para confirmar (avaliação, reputação); forma de confirmação a definir (OD7) |
| Perfis com seguidores comprados ou métricas falsas passam pela verificação manual | Média | Alto | Critérios de verificação definidos; verificação automática na Fase 2 |
| API do Instagram só lê contas Business/Creator, o que limita a verificação automática | Alta | Médio | MVP manual; orientar criadores a migrar para conta profissional |
| Stripe: contas brasileiras não oferecem Pix recorrente (Pix Automático), só Pix avulso | Alta | Médio | Passe recorrente no cartão; Pix para créditos ou passe avulso; confirmar no baseline |
| Calote ou conflito entre as partes sem mediação prejudica a reputação da plataforma | Média | Médio | Termos de uso claros (C08); avaliações (Fase 2); Contratação Protegida (Posterior) |
| Exposição regulatória (CONAR: responsabilidade compartilhada; LGPD) | Média | Médio | Orientação de #publi nas jornadas; validação jurídica antes do lançamento (OD8) |
| Escopo nacional dilui o esforço de captação do piloto | Média | Médio | Comunicação e captação focadas no RJ; cadastro nacional aberto |

### Pontos Abertos

| ID | Ponto | Dono | Bloqueia |
|---|---|---|---|
| OD1 | Valor de receita mensal que libera a Contratação Protegida | Sócios | C17–C23 |
| OD2 | Meta numérica e período de contratações confirmadas que definem o sucesso do MVP | Sócios | — |
| OD3 | Preços e regras do Passe do Anunciante, dos créditos, do destaque e do plano Pro | Sócios | C07, C13, C14 |
| OD4 | Faixas de seguidores que definem nano e micro (e o mínimo para entrar) | Sócios | C02, C03 |
| OD5 | Idade mínima do criador (aceitar menores, com responsável, ou não) | Sócios + jurídico | C02 |
| OD6 | Categorias de anunciante ou produto proibidas ou restritas (ex.: apostas) | Sócios + jurídico | C01, C08 |
| OD7 | Como uma contratação é confirmada (uma parte, as duas, com evidência) | Sócios | C09 |
| OD8 | Validação jurídica de termos de uso, LGPD e CONAR antes do lançamento | Sócios + jurídico | C08 |
| OD9 | Agências entram como público próprio? | Sócios | — |
| OD10 | YouTube e outras redes entram em alguma fase? | Sócios | — |

### Fontes da pesquisa regulatória e de pagamentos

- CONAR, nova edição do guia: [Migalhas — Guia CONAR 2026](https://www.migalhas.com.br/depeso/456124/guia-conar-2026-o-que-todo-influenciador-precisa-saber-agora), [Propmark](https://propmark.com.br/digital/conar-atualiza-guia-de-publicidade-com-influenciadores-e-inclui-regras-sobre-ia/), [Contábeis](https://www.contabeis.com.br/artigos/77061/conar-novas-regras-para-influenciadores-e-ia-a-partir-de-1o-de-junho/), [Mundo do Marketing](https://mundodomarketing.com.br/marketing-de-influencia-entra-na-era-do-compliance-apos-novo-guia-do-conar), [CBAP — Anexo X](https://edisciplinas.usp.br/pluginfile.php/8300774/mod_resource/content/0/CONAR.%20CBAP%20-%20Anexo%20X.pdf)
- LGPD, agentes de pequeno porte: [Resolução CD/ANPD nº 2/2022](https://www.normasbrasil.com.br/norma/resolucao-2-2022_426801.html), [Guia orientativo da ANPD — encarregado](https://www.ba.gov.br/ssp/sites/site-ssp/files/2026-01/41.%20LGPD-ANPD-%20-guia%20orientativo%20-%20encarregado%20tratamento%20dados%20pessoais.pdf)
- Stripe e Pix: [Suporte Stripe — Pix no Brasil](https://support.stripe.com/questions/how-to-enable-pix-as-a-payment-method-in-brazil?locale=pt-BR), [Docs Stripe — Pix](https://docs.stripe.com/payments/pix?locale=pt-BR), [Docs Stripe — Pix Automático](https://docs.stripe.com/payments/pix/pix-automatico)
- Referência do modelo B: [Superprof — termos de uso](https://www.superprof.com.br/tcgu.html)

---

## 7. Histórico de Revisões (Revision History)

| Versão | Data | Autor | Alterações |
|---|---|---|---|
| 0.1 | 2026-12-05 | Tasso Gomes (com sócios) | Versão inicial: modelo híbrido (encontro de partes, depois Contratação Protegida), MVP e pesquisa LGPD/CONAR |
| 1.0 | 2026-12-05 | Tasso Gomes (com sócios) | Aprovada sem alterações de conteúdo |

---

*Gerado com `tsg-flow-product` (etapa Visão). Próxima etapa: Domain Map.*
