---
tsg_artifact: prd
product: influeconnect
capability: CAP-001
version: 1.0
status: approved
updated: 2026-12-05
sources: docs/product/capabilities.md@1.0, docs/product/vision.md@1.0, docs/product/domain-map.md@1.0, docs/product/architecture-baseline.md@1.0
---

# PRD — CAP-001 Cadastro e acesso

## Visão Geral

O InflueConnect precisa de uma porta de entrada para as duas pontas do marketplace e para quem o
opera. Esta entrega permite que **anunciantes** e **criadores** criem conta, por e-mail e senha ou
pela conta Google, entrem e saiam da plataforma e recuperem o acesso. Também registra a declaração
de maioridade e o aceite dos termos, que dizem que a plataforma **não intermedia** o negócio nem o
pagamento entre as partes. O **administrador** entra com segundo fator e gerencia as contas.

O valor de negócio é triplo:
- sem conta não há vitrine (CAP-002), passe (CAP-005) nem contato (CAP-006);
- o aceite registrado dos termos é a proteção jurídica central do modelo de encontro de partes;
- o controle de acesso do administrador protege a receita e as evidências de verificação, que
  contêm dados pessoais.

## Rastreabilidade

### Capacidade e fronteiras

- **Capacidade:** CAP-001 — Cadastro e acesso.
- **Escopo desta entrega:** a capacidade **inteira**:
  - cadastro de anunciante e de criador por e-mail e senha (com confirmação de e-mail) ou Google;
  - declaração de maioridade;
  - aceite versionado dos termos;
  - perfil do anunciante (segmento e região alvo), sem segmentos de categorias proibidas;
  - entrar, sair e recuperar senha;
  - área do administrador com segundo fator obrigatório, para consultar, suspender e reativar
    contas.
- **Fora desta entrega:**
  - exclusão e exportação de conta pelo próprio usuário (direitos do titular na LGPD). Viram um PRD
    próprio da CAP-001 antes do lançamento em produção, junto com OD8 e AB4;
  - código de indicação no cadastro (CAP-012, Fase 2);
  - vitrine do criador (CAP-002).
- **Domínios atravessados:** Contas e Acesso, sem domain doc porque é a única capacidade do domínio
  no horizonte visível, então as regras nascem aqui. Vitrine de Criadores aparece só como dona
  conceitual da lista de regiões.
- **Junta entre os domínios:**
  - a região alvo do anunciante pertence a Contas e Acesso (perfil do anunciante);
  - a **lista padronizada de regiões** pertence conceitualmente à Vitrine de Criadores (Domain Map,
    pontos de atenção). Como esta entrega é a primeira a consumi-la, a lista passa a existir aqui,
    sob o dono declarado;
  - a lista de **segmentos do anunciante** é de Contas e Acesso. Ela é diferente dos **nichos** do
    criador, que são da Vitrine.
- **Dependências entre capacidades:** nenhuma. CAP-002, CAP-005, CAP-012 e todas as que usam conta
  dependem desta.
- **Restrições do baseline:**
  - a API é a única autoridade de identidade (ADR-003);
  - login por e-mail e senha e por Google;
  - segundo fator obrigatório para administrador;
  - nenhum dado pessoal em logs;
  - e-mail transacional pela porta de envio comum (Resend).

### Vision Doc

- **Capacidades atendidas:** C01 (cadastro do anunciante), C02 (conta do criador), C08 (aceite de
  termos) e a parte de usuários da C10 (administração).
- **Restrições globais aplicáveis:** LGPD (coleta mínima, registro de aceite, canal com o titular);
  mercado só Brasil (pt-BR); custo baixo.
- **Non-goals globais respeitados:** a plataforma não intermedia o pagamento entre as partes na
  etapa 1, e os termos aceitos aqui dizem isso; não atende macroinfluenciadores, cujo porte é
  tratado na CAP-002.

### Domain Docs

- **Entidades envolvidas (Contas e Acesso):** Conta, Papel, Perfil do Anunciante, Aceite de Termos,
  Ação Administrativa.
- **Regras nascidas neste PRD:**
  - **RN-01** Toda conta tem exatamente **um papel**: Anunciante, Criador ou Administrador. O papel
    não muda depois do cadastro no MVP.
  - **RN-02** Só se cadastra quem declara ter **18 anos ou mais** (D10). Sem a declaração, a conta
    não é criada.
  - **RN-03** Só se cadastra quem aceita a **versão vigente dos termos**. O aceite registra a versão
    e o momento.
  - **RN-04** Quando os termos ganham nova versão, a pessoa só continua usando a plataforma depois de
    aceitar a nova versão no próximo acesso.
  - **RN-05** O e-mail identifica a conta e é único entre todas as contas, sem diferenciar
    maiúsculas e minúsculas.
  - **RN-06** Conta criada por e-mail e senha nasce com e-mail **não confirmado**. Conta criada ou
    acessada pelo Google tem o e-mail considerado confirmado.
  - **RN-07** Ações que geram valor ou exposição (publicar vitrine, comprar passe ou crédito, abrir
    contato) exigem e-mail confirmado. Cada capacidade dona dessas ações aplica a regra. Esta
    entrega oferece o estado de confirmação e o reenvio do e-mail.
  - **RN-08** A senha tem no mínimo 8 caracteres e não pode ser igual ao e-mail. Tentativas
    repetidas de entrada com senha errada bloqueiam temporariamente a entrada naquela conta.
  - **RN-09** Contas de administrador não são criadas por autocadastro. Elas são provisionadas pela
    operação da plataforma e só acessam a área administrativa depois de configurar o segundo fator
    por aplicativo autenticador.
  - **RN-10** Conta **suspensa** não entra na plataforma, e as sessões abertas dela são encerradas
    na hora. A suspensão exige motivo registrado. A reativação devolve o acesso.
  - **RN-11** Toda ação administrativa sobre uma conta (suspender, reativar) registra quem fez,
    quando, sobre qual conta e o motivo.
  - **RN-12** O anunciante escolhe seu segmento numa **lista fechada**, que não contém as categorias
    proibidas (D15): apostas e jogos de azar (bets, cassinos online e similares), bebidas
    alcoólicas, conteúdo adulto e produtos de saúde. Não existe opção de segmento livre.
  - **RN-13** O anunciante declara, no aceite dos termos, que não vai anunciar produtos ou serviços
    das categorias proibidas. O descumprimento pode levar à suspensão (RN-10).
  - **RN-14** A região alvo do anunciante é **Nacional** ou uma unidade federativa, com município
    opcional, escolhidos na lista padronizada de regiões.
  - **RN-15** Respostas de cadastro, entrada e recuperação de senha não revelam se um e-mail já
    tem conta.
- **Eventos produzidos:** `contas.conta_criada`, `contas.email_confirmado`,
  `contas.termos_aceitos`, `contas.conta_suspensa`, `contas.conta_reativada`.
- **Eventos consumidos:** nenhum.

## Termos Canônicos

| Termo | Definição de negócio | Escopo/Fonte |
|---|---|---|
| Conta | Registro de acesso de uma pessoa à plataforma, com um único papel | Esta entrega (RN-01) |
| Papel | Anunciante, Criador ou Administrador | Domain Map; um por conta (DP-01) |
| Segmento | Ramo de atividade do anunciante, escolhido numa lista fechada | Esta entrega; diferente de **nicho** (criador, Vitrine) |
| Região alvo | Nacional ou UF, com município opcional, onde o anunciante quer divulgar | Visão (glossário); formato nesta entrega |
| Conta suspensa | Conta impedida de entrar por decisão administrativa, com motivo | Esta entrega (RN-10) |
| Versão vigente dos termos | Versão dos termos de uso que precisa estar aceita para usar a plataforma | Esta entrega (RN-03, RN-04) |

## Objetivos

- Permitir que anunciantes e criadores do piloto no Rio de Janeiro criem conta e entrem sem
  intervenção da operação.
- Registrar, em 100% das contas, a declaração de maioridade e o aceite da versão vigente dos termos.
- Dar à operação o controle de acesso necessário para as próximas capacidades: a verificação
  (CAP-003) depende do administrador com segundo fator.
- Medir o funil de entrada: cadastros iniciados, cadastros concluídos e e-mails confirmados, por
  papel e por método (e-mail ou Google).

## Histórias de Usuário

- Como **anunciante**, quero criar minha conta com e-mail e senha ou com minha conta Google, para
  começar a procurar criadores sem burocracia.
- Como **anunciante**, quero informar meu segmento e onde quero divulgar, para receber sugestões de
  criadores da minha região.
- Como **criador**, quero criar minha conta rapidamente, para montar minha vitrine em seguida.
- Como **usuário**, quero recuperar o acesso quando esquecer a senha, sem depender de atendimento.
- Como **usuário**, quero entender e aceitar as regras da plataforma, incluindo que o negócio é
  fechado diretamente entre as partes.
- Como **administrador**, quero entrar com segundo fator, para que minha conta não seja a porta de
  entrada de um ataque.
- Como **administrador**, quero encontrar uma conta e suspendê-la ou reativá-la com motivo, para
  reagir a abuso ou violação dos termos.

## Funcionalidades Principais

### RF-01: Cadastro por e-mail e senha

**Descrição:** a pessoa escolhe o papel (Anunciante ou Criador), informa nome, e-mail e senha,
declara ser maior de 18 anos e aceita a versão vigente dos termos. A conta é criada com e-mail não
confirmado, e um e-mail de confirmação é enviado.

**Critérios de Aceitação:**

- **Given** um visitante na tela de cadastro
  **When** escolhe o papel, preenche nome, e-mail e senha válidos, marca a declaração de maioridade
  e aceita os termos
  **Then** a conta é criada com o papel escolhido e e-mail não confirmado, o aceite registra a
  versão e o momento, um e-mail de confirmação é enviado, e a pessoa entra na plataforma.

- **Given** um visitante preenchendo o cadastro
  **When** não marca a declaração de maioridade ou não aceita os termos
  **Then** o cadastro não é concluído e a pessoa vê qual item falta.

- **Given** um visitante
  **When** informa uma senha com menos de 8 caracteres ou igual ao e-mail
  **Then** o cadastro não é concluído e a regra da senha é exibida.

- **Given** um e-mail que já tem conta
  **When** um visitante tenta se cadastrar com ele
  **Then** a resposta exibida é a mesma de um cadastro bem-sucedido, nenhuma conta nova é criada, e
  o dono do e-mail recebe um aviso de tentativa de cadastro com instruções para entrar ou recuperar
  a senha (RN-15).

**Prioridade:** Must Have
**Rastreabilidade:** RN-01, RN-02, RN-03, RN-05, RN-06, RN-08, RN-15

### RF-02: Confirmação de e-mail

**Descrição:** a pessoa confirma o e-mail pelo link recebido. Enquanto não confirmar, ela vê um
aviso na plataforma e pode pedir o reenvio.

**Critérios de Aceitação:**

- **Given** uma conta com e-mail não confirmado
  **When** a pessoa abre o link de confirmação válido
  **Then** o e-mail passa a confirmado e o aviso some.

- **Given** um link de confirmação expirado ou já usado
  **When** a pessoa o abre
  **Then** ela vê que o link não vale mais e pode pedir um novo.

- **Given** uma conta com e-mail não confirmado
  **When** a pessoa pede o reenvio
  **Then** um novo e-mail é enviado, e só o link mais recente é válido.

**Prioridade:** Must Have
**Rastreabilidade:** RN-06, RN-07

### RF-03: Cadastro e entrada com Google

**Descrição:** a pessoa entra ou se cadastra com a conta Google. No primeiro acesso ela escolhe o
papel, declara a maioridade e aceita os termos. Se o e-mail do Google já pertence a uma conta
criada por e-mail e senha, o Google passa a ser outra forma de entrar na mesma conta (DP-02).

**Critérios de Aceitação:**

- **Given** um visitante sem conta
  **When** escolhe entrar com Google, autoriza, escolhe o papel, declara a maioridade e aceita os
  termos
  **Then** a conta é criada com o papel escolhido e o e-mail confirmado, e a pessoa entra.

- **Given** uma pessoa que já tem conta criada com Google
  **When** entra com Google
  **Then** entra na própria conta sem repetir as etapas de cadastro.

- **Given** uma conta criada por e-mail e senha
  **When** a pessoa entra com Google usando o mesmo e-mail
  **Then** entra na mesma conta, o e-mail passa a confirmado e as duas formas de entrar continuam
  valendo.

- **Given** um visitante que começou o cadastro pelo Google
  **When** desiste antes de aceitar os termos ou declarar a maioridade
  **Then** nenhuma conta é criada.

**Prioridade:** Must Have
**Rastreabilidade:** RN-01, RN-02, RN-03, RN-05, RN-06

### RF-04: Perfil do anunciante

**Descrição:** logo depois do cadastro, o anunciante informa o segmento (lista fechada, sem as
categorias proibidas) e a região alvo (Nacional, ou UF com município opcional). Ele pode alterar
esses dados depois.

**Critérios de Aceitação:**

- **Given** um anunciante recém-cadastrado
  **When** escolhe um segmento e uma região alvo e salva
  **Then** o perfil é salvo e o anunciante segue para a plataforma.

- **Given** um anunciante procurando seu segmento
  **When** abre a lista de segmentos
  **Then** nenhuma opção corresponde às categorias proibidas e não há campo de segmento livre.

- **Given** um anunciante que não completou o perfil
  **When** volta à plataforma
  **Then** é convidado a completar o perfil antes de receber sugestões de criadores.

- **Given** um anunciante com perfil salvo
  **When** altera segmento ou região alvo
  **Then** os novos dados passam a valer.

**Prioridade:** Must Have
**Rastreabilidade:** RN-12, RN-13, RN-14

### RF-05: Entrar e sair

**Descrição:** a pessoa entra com e-mail e senha ou com Google, e sai quando quiser. Depois de
tentativas repetidas com senha errada, a entrada naquela conta fica bloqueada por um tempo.

**Critérios de Aceitação:**

- **Given** uma conta ativa
  **When** a pessoa informa e-mail e senha corretos
  **Then** entra na área correspondente ao seu papel.

- **Given** credenciais incorretas, ou um e-mail sem conta
  **When** a pessoa tenta entrar
  **Then** vê a mesma mensagem genérica nos dois casos (RN-15).

- **Given** tentativas repetidas com senha errada na mesma conta
  **When** o limite é atingido
  **Then** a entrada na conta fica temporariamente bloqueada, e a pessoa vê que pode tentar mais
  tarde ou recuperar a senha.

- **Given** uma pessoa conectada
  **When** escolhe sair
  **Then** a sessão é encerrada naquele dispositivo.

- **Given** uma conta suspensa
  **When** a pessoa tenta entrar
  **Then** a entrada é recusada com a informação de que a conta está suspensa e o canal de contato
  da plataforma.

**Prioridade:** Must Have
**Rastreabilidade:** RN-08, RN-10, RN-15

### RF-06: Recuperação de senha

**Descrição:** a pessoa pede a recuperação informando o e-mail, recebe um link de uso único e com
validade, e define uma nova senha.

**Critérios de Aceitação:**

- **Given** um e-mail com conta
  **When** a pessoa pede a recuperação
  **Then** recebe um e-mail com link de redefinição, e a tela mostra a mesma mensagem exibida para
  um e-mail sem conta (RN-15).

- **Given** um link de redefinição válido
  **When** a pessoa define uma nova senha que atende à regra
  **Then** a senha é trocada, as outras sessões da conta são encerradas e a pessoa pode entrar com a
  nova senha.

- **Given** um link expirado ou já usado
  **When** a pessoa o abre
  **Then** vê que o link não vale mais e pode pedir outro.

- **Given** uma conta criada só com Google
  **When** a pessoa pede a recuperação
  **Then** o e-mail recebido orienta a entrar com Google e oferece a opção de definir uma senha.

**Prioridade:** Must Have
**Rastreabilidade:** RN-08, RN-15

### RF-07: Aceite de nova versão dos termos

**Descrição:** quando a plataforma publica uma nova versão dos termos, cada pessoa precisa aceitá-la
no próximo acesso para continuar.

**Critérios de Aceitação:**

- **Given** uma nova versão vigente dos termos
  **When** uma pessoa que aceitou a versão anterior entra
  **Then** vê a nova versão e só continua depois de aceitá-la, e o novo aceite é registrado.

- **Given** a mesma situação
  **When** a pessoa recusa
  **Then** não continua usando a plataforma e pode sair.

**Prioridade:** Must Have
**Rastreabilidade:** RN-03, RN-04

### RF-08: Acesso do administrador com segundo fator

**Descrição:** contas de administrador são provisionadas pela operação. No primeiro acesso, o
administrador configura o segundo fator por aplicativo autenticador. Depois disso, toda entrada
exige o código.

**Critérios de Aceitação:**

- **Given** uma conta de administrador recém-provisionada
  **When** entra pela primeira vez
  **Then** precisa configurar o segundo fator antes de acessar qualquer função administrativa.

- **Given** um administrador com segundo fator configurado
  **When** informa e-mail, senha e código corretos
  **Then** acessa a área administrativa.

- **Given** um administrador
  **When** informa código errado ou não informa código
  **Then** não acessa a área administrativa.

- **Given** um anunciante ou criador
  **When** tenta acessar a área administrativa
  **Then** o acesso é negado.

- **Given** qualquer visitante
  **When** procura cadastro como administrador
  **Then** essa opção não existe.

**Prioridade:** Must Have
**Rastreabilidade:** RN-01, RN-09

### RF-09: Gestão de contas pelo administrador

**Descrição:** o administrador consulta contas filtrando por papel, situação (ativa ou suspensa) e
e-mail, vê os dados da conta (papel, data de cadastro, método de entrada, confirmação de e-mail,
versão de termos aceita) e suspende ou reativa contas com motivo. A conta afetada recebe um e-mail
avisando da suspensão ou da reativação.

**Critérios de Aceitação:**

- **Given** um administrador na área de contas
  **When** filtra por papel, situação ou e-mail
  **Then** vê as contas correspondentes, paginadas.

- **Given** uma conta ativa
  **When** o administrador a suspende informando o motivo
  **Then** a conta fica suspensa, as sessões dela são encerradas, a pessoa recebe um e-mail de aviso
  e a ação fica registrada com autor, momento e motivo.

- **Given** um administrador tentando suspender
  **When** não informa o motivo
  **Then** a suspensão não acontece.

- **Given** uma conta suspensa
  **When** o administrador a reativa
  **Then** a conta volta a entrar normalmente, a pessoa recebe um e-mail de aviso e a ação fica
  registrada.

- **Given** um administrador
  **When** tenta suspender a própria conta
  **Then** a ação é recusada.

**Prioridade:** Must Have
**Rastreabilidade:** RN-10, RN-11

## Experiência do Usuário

- **Cadastro em uma tela,** com a escolha do papel em destaque ("Quero divulgar meu negócio" ou
  "Quero ser contratado como criador"), o botão "Continuar com Google" e o formulário de e-mail e
  senha.
- **Declaração de maioridade e aceite dos termos** são caixas separadas e explícitas, nunca
  pré-marcadas. O link dos termos abre o texto completo.
- **Depois do cadastro:**
  - o anunciante vai para o perfil (RF-04);
  - o criador é convidado a montar a vitrine (CAP-002; até ela existir, vê uma página de boas-vindas).
- **Aviso de e-mail não confirmado** visível e discreto, com o botão de reenvio.
- **Mensagens de erro** em português claro, que não revelam se um e-mail existe.
- **Acessibilidade:** formulários navegáveis por teclado, com rótulos e mensagens de erro ligadas
  aos campos.
- **Experiência pensada para o celular primeiro,** já que o MVP é uma PWA.

## Decisões de Produto

| ID | Decisão confirmada | Alternativas descartadas e motivo | Impacto no PRD | Registro |
|---|---|---|---|---|
| DP-01 | Um papel por conta no MVP (aprovado em 2026-12-05) | Conta com dois papéis: painel e regras mais complexos sem demanda comprovada | RN-01, RF-01, RF-03 | — |
| DP-02 | Entrar com Google usando o e-mail de uma conta existente liga o Google a essa conta (aprovado em 2026-12-05) | Recusar e exigir senha: atrito alto, e o Google já comprova a posse do e-mail | RF-03 | — |
| DP-03 | Maioridade por **autodeclaração**, sem pedir data de nascimento (aprovado em 2026-12-05) | Pedir data de nascimento: dado pessoal a mais sem verificação real (LGPD, coleta mínima). A identidade do criador é verificada no KYC da Fase 3 | RN-02, RF-01 | — |
| DP-04 | Com e-mail não confirmado, a pessoa entra mas não executa ações de valor (aprovado em 2026-12-05) | Bloquear a entrada até confirmar: mais atrito e abandono no cadastro | RN-07, RF-02 | — |
| DP-05 | Segmentos proibidos ficam fora da lista, junto com declaração nos termos e suspensão como sanção (aprovado em 2026-12-05) | Moderação prévia de cada anunciante: custo operacional desproporcional no piloto | RN-12, RN-13, RF-04 | — |
| DP-06 | Administradores provisionados pela operação, sem tela de criação de administrador no MVP (aprovado em 2026-12-05) | Tela para administrador convidar outro: pouca utilidade com três sócios | RN-09, RF-08 | — |

## Restrições Técnicas de Alto Nível

- Entrada pelo Google e e-mail transacional (confirmação, recuperação, avisos) são integrações
  obrigatórias.
- **LGPD:**
  - coletar só nome, e-mail, papel, segmento e região alvo;
  - registrar versão e momento do aceite;
  - nenhum dado pessoal em logs;
  - manter um canal de contato com o titular, que até o PRD de direitos do titular é um e-mail de
    contato publicado.
- O texto dos termos ainda depende da validação jurídica (OD8). Esta entrega precisa funcionar com
  qualquer versão publicada.

## Não-Objetivos (Fora de Escopo)

- Exclusão e exportação de conta pelo próprio usuário. Vêm num PRD próprio antes do lançamento.
- Troca de papel ou conta com dois papéis.
- Outros provedores de login (Apple, Facebook, Instagram, TikTok).
- Segundo fator para anunciantes e criadores. Pode ser oferecido como opção depois.
- Criação de administradores por tela.
- Código de indicação no cadastro (CAP-012).
- Vitrine do criador, verificação e qualquer cobrança (CAP-002, CAP-003, CAP-005).
- Moderação prévia de anunciantes.

## Métricas de Sucesso

| Métrica | Definição | Alvo | Prazo |
|---|---|---|---|
| Conclusão de cadastro | Cadastros concluídos ÷ cadastros iniciados, por papel e método | Linha de base no piloto; meta definida após 30 dias | 30 dias após abrir o piloto |
| Confirmação de e-mail | Contas com e-mail confirmado em até 7 dias ÷ contas criadas por e-mail e senha | Linha de base no piloto | 30 dias após abrir o piloto |
| Aceite registrado | Contas ativas com aceite da versão vigente ÷ contas ativas | 100% | Contínuo |
| Administradores com segundo fator | Administradores com segundo fator ÷ administradores | 100% | Contínuo |

Não há base histórica para metas numéricas de conversão. Elas serão definidas a partir da linha de
base do piloto.

## Riscos e Mitigações

- **Abandono no cadastro** por excesso de etapas. Mitigação: Google como atalho, poucas perguntas e
  o perfil do anunciante logo depois, sem bloquear a entrada.
- **Contas falsas ou de menores** passando pela autodeclaração. Mitigação: termos com
  responsabilização, suspensão administrativa, verificação do criador (CAP-003) e KYC (Fase 3).
- **Anunciante de categoria proibida** escolhendo um segmento genérico. Mitigação: declaração nos
  termos e suspensão por violação.
- **Termos sem validação jurídica** no lançamento. Mitigação: OD8 resolvido antes de ir para
  produção. O mecanismo de nova versão (RF-07) permite trocar o texto sem retrabalho.

## Questões em Aberto

Nenhuma. Resolvidas na aprovação de 2026-12-05:

- DP-02 a DP-06 aprovadas.
- **Produtos de saúde (D15):** proibidos medicamentos (inclusive os isentos de prescrição),
  suplementos e produtos com alegação terapêutica, e procedimentos médicos e estéticos invasivos.
  Clínicas, academias e serviços de bem-estar sem alegação terapêutica ficam permitidos. A lista de
  segmentos é um dado configurável pela operação, e sua versão inicial é definida na TechSpec dentro
  dessa regra.
