---
tsg_artifact: domain-map
product: influeconnect
version: 1.0
status: approved
updated: 2026-12-05
sources: docs/product/vision.md@1.0
---

# Domain Map — InflueConnect

## Visão geral

O InflueConnect conecta anunciantes a criadores nano e micro. Na etapa 1 ele **não intermedia o
negócio**: oferece vitrine verificada, busca e canal de contato, e a receita vem do que a plataforma
cobra dos próprios usuários (passe, créditos, destaque, plano Pro). Na etapa 2 surge a
**Contratação Protegida**, em que a plataforma passa a custodiar o pagamento entre as partes.

**Fluxos de valor extraídos da visão**

1. **Oferta verificada:** o criador se cadastra, monta a vitrine e tem perfil e seguidores atestados.
2. **Descoberta:** o anunciante encontra criadores por região, nicho, rede, porte e preço.
3. **Conexão paga:** o anunciante usa passe ou crédito para contatar o criador e conversar.
4. **Contratação:** as partes fecham negócio fora da plataforma e registram a contratação
   confirmada, que é a métrica de sucesso do MVP. Na etapa 2, a contratação pode ser protegida.
5. **Confiança e crescimento** (Fase 2): avaliações, mural de campanhas, destaque, Pro e indicação.
6. **Custódia** (Posterior): pagamento retido, repasse, carteira e saque.

**Atores:** Anunciante, Criador e Administrador (sócios).

**Limites desta decomposição:** fronteiras conceituais e dono de cada dado. Agrupar domínios em
aplicações, serviços ou módulos é decisão do baseline arquitetural.

**Resumo dos domínios**

| Domínio | Responsabilidade em uma frase | Natureza | Fase em que nasce |
|---|---|---|---|
| Contas e Acesso | Quem é o usuário, com que papel entra e o que aceitou | Suporte | MVP |
| Vitrine de Criadores | O que cada criador oferece e como se apresenta | Núcleo | MVP |
| Verificação | Atestar que o criador é quem diz ser e tem a audiência que declara | Núcleo | MVP |
| Descoberta | Levar o anunciante aos criadores mais aderentes ao que ele procura | Núcleo | MVP |
| Conexões | Abrir e manter o canal entre anunciante e criador antes de existir negócio | Núcleo | MVP |
| Contratações | Registrar e conduzir os negócios fechados entre anunciante e criador | Suporte | MVP |
| Monetização | Tudo o que a plataforma cobra ou concede em valor aos próprios usuários | Suporte | MVP |
| Reputação | Construir a reputação das partes a partir de contratações reais | Suporte | Fase 2 |
| Custódia e Repasse | Guardar o dinheiro de uma contratação protegida e repassá-lo a quem tem direito | Suporte (regulado) | Posterior |

## Domínios

### Contas e Acesso

- **Responsabilidade:** saber quem é cada usuário, com que papel ele entra (anunciante, criador,
  administrador) e o que ele aceitou.
- **O que não faz:** não guarda a vitrine nem as métricas do criador (Vitrine, Verificação); não
  controla direito de contato nem cobrança (Monetização); não atesta identidade para repasse
  (Verificação).
- **Entidades conceituais:** Conta, Papel, Perfil do Anunciante (segmento, região alvo), Aceite de
  Termos (versão aceita e quando), Indicação de origem (quem indicou esta conta).
- **Linguagem ubíqua:** *Conta*, *Anunciante*, *Criador*, *Administrador*, *Aceite de termos*,
  *Região alvo*, *Código de indicação*.
- **Interações:** é a referência de identidade para todos os domínios; informa a Descoberta sobre o
  segmento e a região alvo do anunciante; informa a Monetização sobre quem indicou quem.
- **Justificativa:** identidade, papel e consentimento são exigidos por todos os fluxos e pela LGPD
  (base do canal com o titular e do registro de aceite). O perfil do anunciante fica aqui porque, na
  etapa 1, ele não tem face pública: são poucos dados de cadastro usados para sugestões.
- **Capacidades:** C01, C08; parte de C02 (conta do criador) e de C15 (registro do indicador).

### Vitrine de Criadores

- **Responsabilidade:** manter o que cada criador oferece e como ele se apresenta aos anunciantes.
- **O que não faz:** não atesta nada (Verificação); não decide a ordem em que criadores aparecem
  (Descoberta); não vende visibilidade (Monetização); não calcula reputação (Reputação).
- **Entidades conceituais:** Perfil do Criador, Rede vinculada (Instagram, TikTok, com @ e
  seguidores **declarados**), Região de atuação, Nicho, Pacote (descrição e preço de referência),
  Mídia kit (trabalhos anteriores, informações de público).
- **Linguagem ubíqua:** *Vitrine*, *Pacote*, *Preço de referência*, *Mídia kit*, *Nicho*,
  *Região de atuação*, *Porte* (nano, micro).
- **Interações:** fornece à Verificação os dados declarados a atestar; fornece à Descoberta o
  conteúdo pesquisável; é referenciada pelas Conexões (contato com um criador e, opcionalmente, um
  pacote).
- **Justificativa:** é o "produto" vendido no marketplace e muda por iniciativa do criador, num
  ritmo próprio. Separá-la da Verificação garante que o criador nunca edite o que foi atestado.
- **Capacidades:** C02 (perfil e redes), C04.

### Verificação

- **Responsabilidade:** atestar que o criador é quem diz ser e tem a audiência que declara.
- **O que não faz:** não edita a vitrine; não decide visibilidade nem ranking; não guarda dados
  bancários nem movimenta valores (Custódia e Repasse).
- **Entidades conceituais:** Pedido de Verificação, Evidência (comprovação enviada pelo criador),
  Decisão (aprovado, reprovado, motivo), Métrica Verificada (seguidores atestados e data), Selo de
  Perfil Verificado, e na etapa 2 a Verificação de Identidade (KYC).
- **Linguagem ubíqua:** *Perfil verificado*, *Seguidores verificados* (diferente de declarados),
  *Evidência*, *Fila de verificação*, *Reverificação*, *KYC*.
- **Interações:** lê da Vitrine o que foi declarado; publica para Vitrine e Descoberta o status e as
  métricas verificadas; atende a Custódia e Repasse (etapa 2) informando se o criador tem KYC
  aprovado.
- **Justificativa:** é o diferencial de confiança do modelo B, já que não há pagamento protegido. O
  processo muda de manual (MVP) para automático via APIs das redes (C16) sem afetar quem consome o
  resultado. Concentrar aqui todo "atestar o criador" evita duas fontes de verdade sobre confiança.
- **Capacidades:** C03, C16; C21 (KYC, Posterior).

### Descoberta

- **Responsabilidade:** levar o anunciante aos criadores mais aderentes ao que ele procura.
- **O que não faz:** não é dona de nenhum dado de criador, de reputação ou de destaque; não cobra
  pelo destaque (Monetização); não abre contato (Conexões).
- **Entidades conceituais:** Busca (critérios: região, nicho, rede, faixa de seguidores, preço),
  Regra de Ordenação (relevância, alcance, destaque, reputação), Sugestão (criadores recomendados ao
  anunciante conforme região alvo e segmento).
- **Linguagem ubíqua:** *Filtro*, *Relevância*, *Ordenação por alcance*, *Sugestão*,
  *Posição destacada*.
- **Interações:** consulta Vitrine (conteúdo), Verificação (selo e métricas verificadas), Reputação
  (nota, Fase 2), Monetização (destaque ativo, Fase 2) e Contas (região alvo e segmento do
  anunciante).
- **Justificativa:** a regra de "quem aparece primeiro" é onde o produto entrega valor ao anunciante
  e onde o destaque pago gera receita. Ela combina sinais de vários domínios e evolui sozinha, então
  merece um dono que não seja nenhum dos fornecedores dos sinais.
- **Capacidades:** C05; consome C13 (destaque) e C12 (reputação).

### Conexões

- **Responsabilidade:** abrir e manter o canal entre anunciante e criador antes de existir um
  negócio.
- **O que não faz:** não registra nem conduz o negócio fechado (Contratações); não decide se o
  anunciante pode pagar ou se tem saldo (Monetização); não publica nada nas redes.
- **Entidades conceituais:** Contato (anunciante, criador, origem, abertura), Conversa e Mensagem,
  Campanha Aberta e Candidatura (mural, Fase 2).
- **Linguagem ubíqua:** *Contato*, *Conversa*, *Abrir contato*, *Campanha aberta*, *Candidatura*.
- **Interações:** pede à Monetização a liberação do contato (consumo de crédito ou validação do
  passe); referencia Contas (participantes) e Vitrine (criador e pacote de interesse); entrega às
  Contratações o contato do qual nasceu um negócio.
- **Justificativa:** o contato é o momento exato em que o modelo B cobra. Ele tem regras próprias
  (o que libera, quem inicia, o que pode ser trocado antes do pagamento) que não pertencem à
  contratação. O mural entra aqui porque uma candidatura é outra forma de abrir contato: o criador
  se aproxima, em vez de ser procurado.
- **Capacidades:** C06; C11 (Fase 2).

### Contratações

- **Responsabilidade:** registrar e conduzir os negócios fechados entre anunciante e criador.
- **O que não faz:** não guarda nem movimenta dinheiro (Custódia e Repasse); não calcula reputação
  (Reputação); não conduz a conversa que antecede o negócio (Conexões).
- **Entidades conceituais:** Contratação (partes, contato de origem, data, modalidade), Confirmação
  (quem confirmou e como, ver OD7). Na etapa 2: Proposta e Contraproposta, Aceite, Entrega
  (comprovação da publicação), Aprovação e Disputa (abertura, mediação, decisão).
- **Linguagem ubíqua:** *Contratação confirmada*, *Modalidade* (direta ou protegida),
  *Proposta*, *Entrega*, *Aprovação*, *Disputa*, *Mediação*.
- **Interações:** nasce de um contato de Conexões; alimenta a Reputação (só se avalia contratação
  confirmada); na etapa 2, orienta a Custódia e Repasse sobre quando reter, liberar, congelar ou
  estornar.
- **Justificativa:** a contratação confirmada é a métrica de sucesso do MVP e é a mesma entidade que,
  na etapa 2, vira contratação protegida. Um dono único do ciclo de vida do negócio permite que a
  etapa 2 acrescente estados (proposta, entrega, disputa) sem redesenhar o MVP, e mantém a decisão
  de negócio ("a entrega foi aprovada") separada do movimento de dinheiro.
- **Capacidades:** C09; C17, C19, C20 (Posterior).

### Monetização

- **Responsabilidade:** tudo o que a plataforma cobra ou concede em valor aos próprios usuários.
- **O que não faz:** não toca no dinheiro pago de anunciante para criador (Custódia e Repasse); não
  decide posição no ranking (Descoberta), só informa que há destaque ativo; não abre contato.
- **Entidades conceituais:** Passe do Anunciante (vigência), Saldo de Créditos e Consumo, Destaque
  (vigência), Plano Pro do Criador, Cobrança (pagamento ao InflueConnect), Prêmio de Indicação,
  Receita da plataforma.
- **Linguagem ubíqua:** *Passe*, *Crédito de contato*, *Direito de contato*, *Destaque*,
  *Plano Pro*, *Indicação qualificada*, *Prêmio*.
- **Interações:** responde às Conexões se um contato pode ser aberto e registra o consumo; informa
  a Descoberta sobre destaques ativos; lê de Contas quem indicou quem para conceder prêmios; fornece
  ao Administrador a receita.
- **Justificativa:** concentra a relação comercial do InflueConnect com seus clientes, que é toda a
  receita da etapa 1. Preços e regras ainda estão em aberto (OD3) e vão mudar muito, por isso ficam
  isolados dos fluxos que os consomem. O Programa de Indicação fica aqui porque o que ele produz é
  valor concedido (prêmio); o registro de "quem indicou" é de Contas.
- **Capacidades:** C07, C13, C14; C15 (regra e prêmio).

### Reputação

- **Responsabilidade:** construir a reputação de anunciantes e criadores a partir de contratações
  reais.
- **O que não faz:** não decide ranking (Descoberta); não verifica perfil (Verificação); não
  registra a contratação (Contratações).
- **Entidades conceituais:** Avaliação (nota, comentário, autor, contratação avaliada), Nota Média,
  Histórico de reputação.
- **Linguagem ubíqua:** *Avaliação*, *Nota*, *Depoimento*.
- **Interações:** só aceita avaliação de contratação confirmada em Contratações; fornece a nota à
  Descoberta e à Vitrine para exibição.
- **Justificativa:** sem intermediação de pagamento, a reputação é a principal fonte de confiança do
  modelo B, e as regras anti-fraude de avaliação evoluem de forma independente. Nasce na Fase 2, mas
  a fronteira é definida agora para que a contratação confirmada (MVP) já sirva de âncora.
- **Capacidades:** C12 (Fase 2).

### Custódia e Repasse

- **Responsabilidade:** guardar o dinheiro de uma contratação protegida e repassá-lo a quem tem
  direito.
- **O que não faz:** não decide se a entrega foi aprovada nem resolve disputas (Contratações); não
  verifica identidade (Verificação); não cobra passe, crédito ou plano (Monetização).
- **Entidades conceituais:** Pagamento Protegido, Valor Retido, Taxa da Plataforma, Repasse (split),
  Carteira do Criador (saldo retido, saldo disponível), Saque, Dados de Recebimento, Estorno,
  Comprovante.
- **Linguagem ubíqua:** *Escrow*, *Retenção*, *Split*, *Repasse*, *Saldo retido*,
  *Saldo disponível*, *Saque*, *Estorno*.
- **Interações:** segue as decisões de Contratações (reter, liberar, congelar, estornar); exige da
  Verificação o KYC aprovado antes de repassar; não depende de Monetização.
- **Justificativa:** dinheiro de terceiros tem risco regulatório, fiscal e de LGPD muito maior que a
  receita própria da Monetização. Isolá-lo garante que a etapa 1 não carregue nenhuma dessas
  obrigações e que a etapa 2 possa ser ligada depois sem tocar na cobrança da plataforma.
- **Capacidades:** C18, C22, C23 (Posterior).

## Dependências entre domínios

| Origem | Destino | Interação de negócio | Responsabilidade dos dados |
|---|---|---|---|
| Vitrine de Criadores | Contas e Acesso | Toda vitrine pertence a uma conta com papel de criador | Contas: conta e papel. Vitrine: perfil público, redes e seguidores declarados, pacotes, mídia kit |
| Verificação | Vitrine de Criadores | Lê o que o criador declarou para atestar | Vitrine: dados declarados |
| Vitrine de Criadores | Verificação | Exibe o selo e os seguidores verificados | Verificação: status, evidência, decisão e métricas verificadas |
| Descoberta | Vitrine de Criadores | Pesquisa e exibe criadores e pacotes | Vitrine |
| Descoberta | Verificação | Filtra e ordena por perfil verificado e seguidores verificados | Verificação |
| Descoberta | Contas e Acesso | Sugere criadores conforme região alvo e segmento do anunciante | Contas: perfil do anunciante |
| Descoberta | Monetização | Coloca à frente quem tem destaque ativo (Fase 2) | Monetização: destaque e vigência. Descoberta: regra de posição |
| Descoberta | Reputação | Ordena e exibe por nota (Fase 2) | Reputação: avaliações e nota |
| Conexões | Monetização | Libera a abertura do contato e registra o consumo do direito de contato | Monetização: passe, saldo e consumo. Conexões: o contato aberto |
| Conexões | Contas e Acesso | Identifica as partes do contato | Contas |
| Conexões | Vitrine de Criadores | O contato aponta para um criador e, opcionalmente, um pacote | Vitrine |
| Contratações | Conexões | Toda contratação nasce de um contato ou candidatura | Conexões: contato e conversa. Contratações: a contratação |
| Reputação | Contratações | Só se avalia uma contratação confirmada | Contratações: contratação e confirmação. Reputação: avaliação |
| Vitrine de Criadores | Reputação | Exibe nota e depoimentos no perfil (Fase 2) | Reputação |
| Monetização | Contas e Acesso | Cobra a conta pagante; concede prêmio a quem indicou | Contas: conta e "indicado por". Monetização: cobrança, regra de qualificação e prêmio |
| Custódia e Repasse | Contratações | Retém ao contratar, libera na aprovação, congela na disputa, estorna na decisão (Posterior) | Contratações: estado e decisões da contratação. Custódia: valores e movimentos |
| Custódia e Repasse | Verificação | Só repassa a criador com KYC aprovado (Posterior) | Verificação: status de KYC. Custódia: dados de recebimento |

## Pontos de atenção

- **Administração não é domínio.** O painel do administrador (C10) é uma visão sobre vários
  domínios: usuários em Contas, fila de verificação em Verificação, passes, créditos e receita em
  Monetização, disputas em Contratações (Posterior). Cada domínio expõe as próprias operações de
  administração; como o painel é montado é decisão do baseline.
- **Listas compartilhadas** de região, nicho e rede são usadas por Contas (região alvo), Vitrine
  (atuação e nicho) e Descoberta (filtros). Dono conceitual provisório: **Vitrine de Criadores**.
  Se a lista crescer (cidades de todo o Brasil, nichos administrados), é candidata a virar um
  subdomínio genérico de referência.
- **Notificações** não aparecem como capacidade da visão (estão em "ideias sem fase"). Quando
  entrarem, são um subdomínio genérico acionado pelos eventos dos domínios, sem regra de negócio
  própria.
- **Fusões consideradas e rejeitadas:**
  - *Vitrine + Verificação:* rejeitada para que o criador nunca edite o que foi atestado e para que
    a troca de manual para automático não afete a vitrine.
  - *Conexões + Contratações:* rejeitada porque o contato é o ponto de cobrança do modelo B e a
    contratação é o ponto de medição e, depois, de custódia. As regras e o ritmo de mudança são
    diferentes.
  - *Monetização + Custódia e Repasse:* rejeitada por risco regulatório e fiscal. Receita própria e
    dinheiro de terceiros não se misturam.
- **Candidatos a divisão no futuro:**
  - *Programa de Indicação* (hoje em Monetização), se ganhar regras próprias como níveis,
    campanhas e antifraude.
  - *Mural de Campanhas* (hoje em Conexões), se crescer para seleção, briefing coletivo e
    contratação em lote.
  - *KYC* (hoje em Verificação), se o provedor de pagamento da etapa 2 exigir que ele fique junto
    da custódia.
- **Lacunas da visão que afetam regras, não fronteiras:**
  - Como a contratação é confirmada (OD7): afeta Contratações e Reputação.
  - Quem pode iniciar um contato e se responder a uma candidatura também consome direito de
    contato: afeta Conexões e Monetização. Ver o ponto de atenção abaixo.
  - Faixas de nano e micro (OD4): afetam Vitrine, Verificação e Descoberta.
  - Categorias proibidas (OD6): afetam Contas ou Vitrine, conforme a regra que for escolhida.
- **Quem paga pelo contato.** A visão diz "paga-se para contatar" do lado do anunciante. Com o
  mural (Fase 2), a iniciativa pode vir do criador. Este mapa assume que liberar uma conversa é
  sempre uma decisão da Monetização, seja quem for que inicie. A regra exata vai para o PRD de
  Conexões.

## Decisões estruturais conceituais

| # | Decisão | Origem |
|---|---|---|
| DM1 | Seguidores **declarados** (Vitrine) e **verificados** (Verificação) são conceitos distintos, com donos distintos | Visão: verificação como base de confiança (C03, C16) |
| DM2 | A **contratação confirmada** do MVP e a **contratação protegida** da etapa 2 são a mesma entidade em Contratações, distinguidas pela modalidade | Visão: modelo híbrido; C09 é a métrica de sucesso |
| DM3 | **Receita própria** (Monetização) e **dinheiro de terceiros** (Custódia e Repasse) são domínios separados | Visão: etapa 1 sem intermediação; riscos LGPD e fiscais |
| DM4 | Liberar um contato é decisão da **Monetização**, e abrir e manter o contato é das **Conexões** | Visão: "paga-se para contatar" (C06, C07) |
| DM5 | **Descoberta** não é dona de dados: combina sinais de Vitrine, Verificação, Reputação e Monetização | Visão: busca com filtros e destaque pago (C05, C13) |
| DM6 | **Administração** é uma visão sobre os domínios, não um domínio | Visão: C10 abrange usuários, verificação e receita |
| DM7 | **KYC** fica em Verificação, e **dados de recebimento** ficam em Custódia e Repasse | Visão: C21 e C22; candidata a revisão no baseline da etapa 2 |

## Rastreabilidade capacidade → domínio

| Capacidade | Domínio dono | Fase |
|---|---|---|
| C01 Cadastro de anunciante | Contas e Acesso | MVP |
| C02 Cadastro de criador | Contas e Acesso (conta) + Vitrine de Criadores (perfil e redes) | MVP |
| C03 Verificação manual | Verificação | MVP |
| C04 Vitrine, pacotes e mídia kit | Vitrine de Criadores | MVP |
| C05 Busca, filtros e ordenação | Descoberta | MVP |
| C06 Contato e conversa | Conexões | MVP |
| C07 Passe e créditos | Monetização | MVP |
| C08 Aceite de termos | Contas e Acesso | MVP |
| C09 Contratação confirmada | Contratações | MVP |
| C10 Administração | Visão sobre os domínios (DM6) | MVP |
| C11 Mural de campanhas | Conexões | Fase 2 |
| C12 Avaliações | Reputação | Fase 2 |
| C13 Destaque pago | Monetização (venda) + Descoberta (posição) | Fase 2 |
| C14 Plano Pro do criador | Monetização | Fase 2 |
| C15 Indicação | Monetização (regra e prêmio) + Contas e Acesso (registro do indicador) | Fase 2 |
| C16 Verificação automática | Verificação | Fase 2 |
| C17 Proposta formal | Contratações | Posterior |
| C18 Pagamento protegido e split | Custódia e Repasse | Posterior |
| C19 Entrega e liberação | Contratações (aprovação) + Custódia e Repasse (liberação) | Posterior |
| C20 Disputa e mediação | Contratações | Posterior |
| C21 KYC | Verificação | Posterior |
| C22 Carteira e saque | Custódia e Repasse | Posterior |
| C23 Comprovante | Custódia e Repasse | Posterior |
