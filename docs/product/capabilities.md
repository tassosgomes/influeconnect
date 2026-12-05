---
tsg_artifact: capability-backlog
product: influeconnect
version: 1.0
status: approved
updated: 2026-12-05
sources: docs/product/vision.md@1.0, docs/product/domain-map.md@1.0, docs/product/architecture-baseline.md@1.0
---

# Backlog de Capacidades — InflueConnect

## Estratégia de Sequenciamento

1. **Oferta antes da demanda.** O piloto no Rio de Janeiro precisa de criadores cadastrados e
   verificados antes de abrir para anunciantes, senão o anunciante paga e não acha ninguém (risco de
   liquidez da visão). A ordem do MVP segue a cadeia **cadastro → vitrine → verificação → busca →
   passe/créditos → contato → contratação confirmada**.
2. **Cobrança antes do contato.** O contato é o ponto de cobrança do modelo B (Domain Map DM4).
   CAP-005 não depende da vitrine e pode ser feita em paralelo com CAP-002 a CAP-004, mas precisa
   estar pronta antes de CAP-006.
3. **A métrica fecha o MVP.** A contratação confirmada (CAP-007) é o critério de sucesso da visão.
   O MVP só está completo com ela.
4. **Administração distribuída.** Pela decisão DM6 do Domain Map, não existe capacidade "Admin".
   Cada capacidade entrega as próprias operações administrativas: usuários em CAP-001, fila de
   verificação em CAP-003, receita em CAP-005 e indicadores de contratação em CAP-007. Juntas, elas
   cobrem a C10 da visão.
5. **Fase 2** aumenta retenção, receita e confiança sobre o MVP já validado. **Fase 3** é a
   Contratação Protegida, que equivale à fase "Posterior" da visão. O desenvolvimento dela só
   começa quando a receita mensal passar de R$ 2 mil por 3 meses seguidos (D14) e o provedor
   estiver escolhido (OD11).

## Definição do MVP

| Ordem | Capacidade | Origem na visão | Depende de |
|---|---|---|---|
| 1 | CAP-001 — Cadastro e acesso | C01, C02, C08, C10 | — |
| 2 | CAP-002 — Vitrine do criador | C02, C04 | CAP-001 |
| 3 | CAP-003 — Verificação manual do criador | C03, C10 | CAP-002 |
| 4 | CAP-004 — Busca e vitrine pública | C05 | CAP-002, CAP-003 |
| 5 | CAP-005 — Passe e créditos do anunciante | C07, C10 | CAP-001 |
| 6 | CAP-006 — Contato e conversa | C06 | CAP-004, CAP-005 |
| 7 | CAP-007 — Contratação confirmada | C09, C10 | CAP-006 |

**Critério de sucesso:** número de contratações confirmadas (CAP-007). A meta numérica é OD2.

**Fora do MVP, igual à visão:** Fase 2 (C11–C16) e Contratação Protegida (C17–C23). Nenhuma
capacidade mudou de fase em relação à visão.

## Capacidades por Domínio

### Domínio: Contas e Acesso

#### CAP-001 — Cadastro e acesso

- **Objetivo:** permitir que anunciantes e criadores criem conta, entrem na plataforma e aceitem os
  termos, e que o administrador gerencie usuários.
- **Valor de negócio:** porta de entrada das duas pontas. Registra o aceite dos termos, que declaram
  que a plataforma não intermedia o negócio (proteção jurídica e LGPD).
- **Fluxo:** o usuário escolhe ser anunciante ou criador → cadastra-se por e-mail e senha (com
  confirmação de e-mail) ou Google → declara ser maior de 18 anos (só maiores são aceitos, D10) → aceita a versão vigente dos termos → o anunciante informa
  segmento e região alvo, e segmentos de categorias proibidas são recusados (D15) → recupera senha quando precisar. O administrador entra com 2FA, consulta,
  suspende e reativa contas.
- **Dependências:** nenhuma capacidade; domínio Contas e Acesso; e-mail transacional (Resend).
- **Origem na visão:** C01, C02, C08, C10.
- **Prioridade:** Alta
- **Fase:** MVP

### Domínio: Vitrine de Criadores

#### CAP-002 — Vitrine do criador

- **Objetivo:** permitir que o criador monte e mantenha sua vitrine: redes (Instagram, TikTok) com @
  e seguidores declarados, região de atuação, nicho, pacotes com preço de referência e mídia kit.
- **Valor de negócio:** é a oferta do marketplace, aquilo que o anunciante procura e paga para
  contatar.
- **Fluxo:** o criador completa o perfil → vincula as redes, informando @ e seguidores (porte pelas
  faixas de D11: nano de 1 mil a 10 mil, micro de 10 mil a 100 mil; mínimo de 1 mil para entrar) → escolhe
  região e nicho em listas padronizadas → cria, edita e pausa pacotes → adiciona trabalhos e
  informações de público ao mídia kit → publica a vitrine.
- **Dependências:** CAP-001; domínio Vitrine de Criadores.
- **Origem na visão:** C02, C04.
- **Prioridade:** Alta
- **Fase:** MVP

### Domínio: Verificação

#### CAP-003 — Verificação manual do criador

- **Objetivo:** permitir que o criador peça verificação enviando evidências, e que o administrador
  aprove ou reprove, gerando o selo de perfil verificado e os seguidores verificados.
- **Valor de negócio:** sem pagamento protegido, a verificação é o principal diferencial de
  confiança do modelo B.
- **Fluxo:** o criador envia as evidências de cada rede → o pedido entra na fila de verificação → o
  administrador analisa e decide, registrando o motivo → aprovado, o perfil recebe o selo e os
  seguidores verificados; reprovado, o criador vê o motivo e pode reenviar.
- **Dependências:** CAP-002; domínio Verificação; arquivos privados no R2.
- **Origem na visão:** C03, C10.
- **Prioridade:** Alta
- **Fase:** MVP

#### CAP-013 — Verificação automática pelas redes

- **Objetivo:** verificar perfil e seguidores pela conexão com as APIs do Instagram e do TikTok,
  além da reverificação periódica.
- **Valor de negócio:** escala a verificação sem trabalho manual e reduz fraude.
- **Fluxo:** o criador conecta a conta da rede → a plataforma lê os dados autorizados → atualiza as
  métricas verificadas → reverifica periodicamente.
- **Dependências:** CAP-003; domínio Verificação.
- **Origem na visão:** C16.
- **Prioridade:** Média
- **Fase:** Fase 2

#### CAP-014 — Verificação de identidade do criador (KYC)

- **Objetivo:** validar identidade e dados do criador exigidos para receber repasses da Contratação
  Protegida.
- **Valor de negócio:** requisito regulatório e do provedor de pagamento para repassar dinheiro de
  terceiros.
- **Fluxo:** o criador que quer aceitar contratações protegidas envia dados de identidade → a
  plataforma valida, com o provedor quando ele exigir → o status de KYC libera o recebimento.
- **Dependências:** CAP-003; domínio Verificação; provedor da Contratação Protegida (OD11).
- **Origem na visão:** C21.
- **Prioridade:** Baixa
- **Fase:** Fase 3

### Domínio: Descoberta

#### CAP-004 — Busca e vitrine pública

- **Objetivo:** permitir que qualquer visitante veja as vitrines públicas e que o anunciante busque e
  filtre criadores por região, nicho, rede, faixa de seguidores e preço, com ordenação e sugestões
  pela sua região alvo.
- **Valor de negócio:** é onde o anunciante encontra valor antes de pagar. As páginas públicas
  indexáveis trazem anunciantes e criadores por busca orgânica.
- **Fluxo:** o visitante ou anunciante abre a busca → aplica filtros → ordena por relevância ou
  alcance → abre a vitrine pública do criador, com selo e seguidores verificados → o anunciante
  logado vê sugestões pela região alvo e pelo segmento.
- **Dependências:** CAP-002, CAP-003; domínio Descoberta.
- **Origem na visão:** C05.
- **Prioridade:** Alta
- **Fase:** MVP

### Domínio: Conexões

#### CAP-006 — Contato e conversa

- **Objetivo:** permitir que o anunciante abra contato com um criador, usando o passe ou um crédito,
  e que os dois conversem em tempo real dentro da plataforma.
- **Valor de negócio:** é o momento em que o modelo B gera receita e em que o negócio começa.
- **Fluxo:** o anunciante escolhe um criador (e, opcionalmente, um pacote) → abre o contato → a
  Monetização libera e registra o consumo → a conversa é criada → as partes trocam mensagens com
  aviso de novas mensagens.
- **Dependências:** CAP-004, CAP-005; domínios Conexões e Monetização.
- **Origem na visão:** C06.
- **Prioridade:** Alta
- **Fase:** MVP

#### CAP-008 — Mural de campanhas abertas

- **Objetivo:** permitir que o anunciante publique uma campanha aberta (região, nicho, porte,
  orçamento) e que criadores se candidatem.
- **Valor de negócio:** fecha vários criadores de uma vez e traz o anunciante de volta à plataforma
  (mitiga o risco de retenção).
- **Fluxo:** o anunciante publica a campanha → criadores aderentes veem e se candidatam → o
  anunciante analisa as candidaturas → a candidatura escolhida abre uma conversa, conforme a regra de
  direito de contato (OD12).
- **Dependências:** CAP-006, CAP-005; domínios Conexões e Monetização.
- **Origem na visão:** C11.
- **Prioridade:** Média
- **Fase:** Fase 2

### Domínio: Contratações

#### CAP-007 — Contratação confirmada

- **Objetivo:** permitir que anunciante e criador registrem que fecharam negócio a partir de um
  contato, e que o administrador acompanhe os indicadores de contratação.
- **Valor de negócio:** é o critério de sucesso do MVP e a âncora das avaliações (Fase 2) e da
  Contratação Protegida (Fase 3).
- **Fluxo:** dentro da conversa, uma das partes registra que a contratação foi fechada → a
  a outra parte confirma em até X dias, ou a contratação fica "não confirmada" e não conta (D13) → a contratação fica registrada com as partes e a origem → o
  administrador vê os indicadores (contatos abertos, contratações confirmadas).
- **Dependências:** CAP-006; domínio Contratações.
- **Origem na visão:** C09, C10.
- **Prioridade:** Alta
- **Fase:** MVP

#### CAP-015 — Proposta e contratação protegida

- **Objetivo:** permitir que o anunciante proponha valor e briefing, que o criador aceite ou faça
  contraproposta, e que o anunciante pague com retenção até a entrega, descontada a taxa da
  plataforma.
- **Valor de negócio:** risco zero para as duas partes e receita por transação.
- **Fluxo:** o anunciante envia a proposta → o criador aceita ou contrapropõe → aceita a proposta, o
  anunciante paga → o valor fica retido em Custódia e Repasse → a contratação protegida fica ativa.
- **Dependências:** CAP-007, CAP-014; domínios Contratações e Custódia e Repasse; provedor (OD11).
- **Origem na visão:** C17, C18.
- **Prioridade:** Baixa
- **Fase:** Fase 3

#### CAP-016 — Entrega, liberação do repasse e comprovante

- **Objetivo:** permitir que o criador comprove a publicação, que o anunciante aprove (ou que a
  aprovação aconteça automaticamente após prazo) e que o repasse seja liberado com comprovante.
- **Valor de negócio:** encerra o ciclo da contratação protegida e paga o criador.
- **Fluxo:** o criador envia o link da publicação → o anunciante aprova, ou o prazo vence → a
  Custódia libera o repasse para a carteira do criador → as partes recebem o comprovante.
- **Dependências:** CAP-015, CAP-017; domínios Contratações e Custódia e Repasse.
- **Origem na visão:** C19, C23.
- **Prioridade:** Baixa
- **Fase:** Fase 3

#### CAP-018 — Disputa e mediação

- **Objetivo:** permitir que uma das partes abra disputa sobre uma contratação protegida, congelando
  o repasse, e que o administrador decida entre liberar ou estornar.
- **Valor de negócio:** sustenta a promessa de proteção quando há descumprimento.
- **Fluxo:** a parte abre a disputa com evidências → o repasse é congelado → o administrador media e
  decide → a Custódia libera ao criador ou estorna ao anunciante.
- **Dependências:** CAP-016; domínios Contratações e Custódia e Repasse.
- **Origem na visão:** C20.
- **Prioridade:** Baixa
- **Fase:** Fase 3

### Domínio: Monetização

#### CAP-005 — Passe e créditos do anunciante

- **Objetivo:** permitir que o anunciante compre o Passe do Anunciante (R$ 29,90 por mês, recorrente
  no cartão) ou créditos por contato (R$ 9,99 por contato, avulso, cartão ou Pix), e que o
  administrador acompanhe vendas e receita. Preços decididos em D12.
- **Valor de negócio:** toda a receita do MVP.
- **Fluxo:** o anunciante escolhe passe ou créditos → paga em tela hospedada pelo Stripe → o webhook
  confirma o pagamento → o direito de contato é liberado (vigência do passe ou saldo de créditos) →
  o anunciante gerencia ou cancela o passe → o administrador vê vendas e receita.
- **Dependências:** CAP-001; domínio Monetização; Stripe.
- **Origem na visão:** C07, C10.
- **Prioridade:** Alta
- **Fase:** MVP

#### CAP-010 — Destaque pago do criador

- **Objetivo:** permitir que o criador compre destaque para aparecer antes e mais vezes nas buscas e
  sugestões.
- **Valor de negócio:** receita do lado do criador e mais visibilidade para quem investe.
- **Fluxo:** o criador escolhe o destaque e o período → paga → o destaque ativo é informado à
  Descoberta → ao fim da vigência, a posição volta ao normal.
- **Dependências:** CAP-004, CAP-005; domínios Monetização e Descoberta.
- **Origem na visão:** C13.
- **Prioridade:** Média
- **Fase:** Fase 2

#### CAP-011 — Plano Pro do criador

- **Objetivo:** permitir que o criador assine o plano Pro, com benefícios de vitrine e visibilidade.
- **Valor de negócio:** receita recorrente do lado do criador.
- **Fluxo:** o criador assina o Pro → os benefícios são liberados na vitrine e na Descoberta → a
  renovação ou o cancelamento ajusta os benefícios.
- **Dependências:** CAP-002, CAP-005; domínios Monetização, Vitrine de Criadores e Descoberta.
- **Origem na visão:** C14.
- **Prioridade:** Baixa
- **Fase:** Fase 2

#### CAP-012 — Indique e Ganhe

- **Objetivo:** permitir que usuários indiquem novos usuários por código e recebam prêmio por
  indicação qualificada.
- **Valor de negócio:** crescimento orgânico das duas pontas a custo baixo.
- **Fluxo:** o usuário compartilha seu código → o indicado informa o código no cadastro → quando a
  indicação se qualifica, o indicador recebe o prêmio (por exemplo, créditos).
- **Dependências:** CAP-001, CAP-005; domínios Contas e Acesso e Monetização.
- **Origem na visão:** C15.
- **Prioridade:** Baixa
- **Fase:** Fase 2

### Domínio: Reputação

#### CAP-009 — Avaliações

- **Objetivo:** permitir que anunciante e criador avaliem um ao outro após uma contratação
  confirmada, com a nota exibida na vitrine e usada na busca.
- **Valor de negócio:** confiança construída por histórico real, que substitui parte da segurança
  que o pagamento protegido daria.
- **Fluxo:** contratação confirmada → cada parte pode avaliar a outra → a nota média é atualizada →
  a vitrine e a Descoberta passam a exibir e considerar a nota.
- **Dependências:** CAP-007, CAP-004; domínios Reputação, Contratações e Descoberta.
- **Origem na visão:** C12.
- **Prioridade:** Média
- **Fase:** Fase 2

### Domínio: Custódia e Repasse

#### CAP-017 — Carteira e saque do criador

- **Objetivo:** permitir que o criador acompanhe saldo retido e disponível das contratações
  protegidas, cadastre os dados de recebimento e saque.
- **Valor de negócio:** é como o criador recebe na Contratação Protegida.
- **Fluxo:** o criador cadastra os dados de recebimento → acompanha os saldos → solicita o saque do
  saldo disponível → recebe a transferência.
- **Dependências:** CAP-014, CAP-015; domínio Custódia e Repasse; provedor (OD11).
- **Origem na visão:** C22.
- **Prioridade:** Baixa
- **Fase:** Fase 3

## Dependências entre Capacidades

| Capacidade | Depende de | Motivo |
|---|---|---|
| CAP-002 | CAP-001 | A vitrine pertence a uma conta de criador |
| CAP-003 | CAP-002 | Verifica o que foi declarado na vitrine |
| CAP-004 | CAP-002, CAP-003 | Busca sobre vitrines, com selo e seguidores verificados |
| CAP-005 | CAP-001 | O passe e os créditos pertencem a uma conta de anunciante |
| CAP-006 | CAP-004, CAP-005 | O contato parte de um criador encontrado e consome direito de contato |
| CAP-007 | CAP-006 | Toda contratação nasce de um contato |
| CAP-008 | CAP-006, CAP-005 | A candidatura vira conversa e segue a regra de direito de contato |
| CAP-009 | CAP-007, CAP-004 | Só se avalia contratação confirmada; a nota alimenta a busca |
| CAP-010 | CAP-004, CAP-005 | O destaque muda a posição na busca e é cobrado |
| CAP-011 | CAP-002, CAP-005 | Benefícios de vitrine com cobrança recorrente |
| CAP-012 | CAP-001, CAP-005 | O código é registrado no cadastro; o prêmio é valor concedido |
| CAP-013 | CAP-003 | Automatiza a verificação existente |
| CAP-014 | CAP-003 | Amplia a verificação para identidade |
| CAP-015 | CAP-007, CAP-014 | A contratação protegida é uma modalidade da contratação e exige KYC |
| CAP-016 | CAP-015, CAP-017 | Libera o repasse para a carteira |
| CAP-017 | CAP-014, CAP-015 | A carteira recebe valores retidos de criadores com KYC aprovado |
| CAP-018 | CAP-016 | A disputa acontece antes da liberação do repasse |

**Impacto no baseline.** Todas as capacidades são atendidas pelo grupo inicial do monólito modular.
As de Fase 3 (CAP-014 a CAP-018) usam o módulo `Escrow`, candidato prioritário à extração. A
escolha do provedor (OD11) pode acionar o gatilho regulatório do critério de extração, e nesse caso
uma ADR decide antes de CAP-015.

## Riscos Estratégicos

| Risco | Capacidades | Dono | Mitigação |
|---|---|---|---|
| Liquidez no piloto: anunciante paga e não encontra criadores verificados | CAP-002, CAP-003, CAP-004, CAP-005 | Sócios | Captar e verificar criadores no RJ antes de abrir a venda de passes e créditos |
| Verificação manual vira gargalo no piloto | CAP-003 | Sócios | Critérios claros de evidência; antecipar CAP-013 se a fila crescer |
| Contratação confirmada sub-registrada distorce a métrica de sucesso | CAP-007 | Sócios | Dupla confirmação (D13) evita inflar a métrica; avaliações (CAP-009) incentivam o registro |
| Retenção baixa do Passe do Anunciante | CAP-005, CAP-008 | Sócios | Créditos avulsos no MVP; mural na Fase 2 |
| Preços de destaque e plano Pro indefinidos | CAP-010, CAP-011 | Sócios | Decidir OD13 antes dos PRDs de CAP-010 e CAP-011 |
| Tarifa fixa do meio de pagamento pesa mais no crédito de R$ 9,99 | CAP-005 | Sócios | Conferir a margem líquida por meio de pagamento no PRD de CAP-005 |
| Termos, LGPD e CONAR sem validação jurídica impedem o lançamento | CAP-001 e lançamento | Sócios + jurídico | OD8 e AB4 resolvidos antes de ir para produção, sem bloquear o desenvolvimento |
| Contratação Protegida sem provedor viável no Brasil | CAP-014 a CAP-018 | Sócios | OD11 com ADR antes de CAP-015; o gatilho de receita (D14) dá tempo para avaliar |
