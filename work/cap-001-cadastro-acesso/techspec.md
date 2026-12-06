---
tsg_artifact: techspec
product: influeconnect
capability: CAP-001
version: 1.1
status: approved
updated: 2026-12-05
sources: work/cap-001-cadastro-acesso/prd.md@1.0, work/cap-001-cadastro-acesso/contracts.md@1.1
---

# TechSpec — CAP-001 Cadastro e acesso

> **Escopo:** Full-stack (API .NET: módulos `Accounts` e `Creators`; Worker; web Next.js)
> **Modo:** Pipeline + API-First
> **PRD de origem:** `work/cap-001-cadastro-acesso/prd.md` (v1.0)
> **Contratos de integração:** [`contracts.md`](contracts.md) (v1.1) e [`api-contract.yaml`](api-contract.yaml) (1.0.1)
> **Data:** 2026-12-05
> **Status:** Aprovado (2026-12-05)
> **Handoff:** approved — pode alimentar o Task Creator

**Base de código:** a fundação da branch `chore/fundacao` (commit `eebeee3`, ainda não integrada à
`main`). Ela foi verificada de forma independente em 2026-12-05: `dotnet build` sem avisos nem
erros e `dotnet test` com 138/138 aprovados. Os caminhos citados aqui são relativos à raiz do
repositório depois do merge da fundação. Até lá, as tasks ficam bloqueadas pelo gate
(`foundation: pending`).

---

## Resumo Executivo

- **Identidade em duas partes.** O agregado de domínio `Account` guarda papel, situação, termos,
  perfil do anunciante e histórico administrativo. A credencial fica numa porta de aplicação
  implementada com **ASP.NET Core Identity** (`AddIdentityCore`), que cuida de hash de senha, login
  externo do Google e chave do autenticador TOTP. As duas partes compartilham o mesmo Id (UUIDv7).
  O domínio não depende do Identity.
- **Tokens próprios.**
  - Token de acesso **JWT de 15 minutos**.
  - Token de renovação **opaco de 30 dias**, guardado só como hash e **rotacionado**. Reutilizar um
    token já usado revoga a família inteira.
  - Tokens de confirmação de e-mail, redefinição de senha e desafio de 2FA são aleatórios, com
    validade e propósito, guardados só como hash. Emitir um novo invalida os anteriores do mesmo
    propósito: é o que cumpre "só o link mais recente vale".
- **Gate de conta em toda requisição autenticada.** Uma consulta por chave primária confere se a
  conta está ativa e se o aceite de termos está em dia. Com isso, a suspensão e uma nova versão dos
  termos valem **na hora**, sem esperar o token de acesso expirar.
- **E-mail sempre depois do commit,** pelo outbox do módulo. O evento carrega só identificadores.
  O handler no Worker gera o token na hora do envio e envia pela porta de e-mail (Resend em
  produção, arquivo local em desenvolvimento). Nem token nem e-mail ficam gravados no outbox.
- **Web como BFF de sessão.** O servidor do Next.js guarda os tokens num cookie `HttpOnly` cifrado,
  renova o token de acesso quando ele expira e protege as rotas por papel. O navegador nunca vê os
  tokens.
- **Trade-off principal:** o gate por requisição custa uma consulta a mais em cada chamada
  autenticada. Em troca, a suspensão é imediata (RN-10) e o bloqueio por termos (RN-04) não depende
  de cada endpoint lembrar de checar. No volume do piloto, esse custo é desprezível. Escalar exige
  cache com invalidação por evento, que fica para depois.

---

## Arquitetura da Solução

### Bloco Backend

**Módulo `Accounts`:**
- **Agregado `Account`:** Id, `Role` (advertiser, creator ou admin; imutável, RN-01), `Name`,
  `Email` normalizado (único, RN-05), `EmailConfirmed`, `Status` (active ou suspended), coleção de
  `TermsAcceptance` (versão e momento), `AdvertiserProfile` opcional (segmento e região alvo) e
  coleção de `AdminAction` (ação, motivo, autor e momento, RN-11).
  - Invariantes no domínio: papel fixo; suspender exige motivo e conta ativa; reativar exige conta
    suspensa; perfil de anunciante só em conta `advertiser`; região alvo coerente com o escopo
    (RN-14).
- **Entidades de suporte do módulo:** `TermsVersion` (versão, data de publicação, URL, vigente),
  `AdvertiserSegment` (id, nome, ativo), `RefreshToken` (hash, família, expiração, revogação, uso),
  `OneTimeToken` (hash, propósito, conta, expiração, uso) e `MfaChallenge` (hash, conta, expiração,
  tentativas).
- **Porta de credencial** (Application → Infra com Identity): criar credencial com senha; criar sem
  senha (admin provisionado; conta Google); verificar senha; definir senha; ligar login externo
  Google; obter ou gerar a chave do autenticador; verificar código TOTP; marcar 2FA habilitado.
- **Porta de tokens de sessão:** emitir JWT; emitir, rotacionar e revogar o token de renovação
  (por família ou por conta).
- **Porta de verificação do Google:** valida o ID token (assinatura, emissor, audiência entre os
  client IDs configurados, expiração e `email_verified`) e devolve o e-mail e o identificador do
  Google (`sub`).
- **Porta de limite de tentativas de login:** contador de falhas por hash do e-mail normalizado,
  com 5 falhas em 15 minutos levando a bloqueio de 15 minutos. Ele vale para e-mail com e sem conta
  (RN-15), em memória, coerente com a premissa de instância única do baseline.
- **Transações:** cada caso de uso grava o agregado, os tokens e as mensagens do outbox na mesma
  transação do `AccountsDbContext`, que já existe na fundação. A credencial do Identity usa o mesmo
  contexto e o mesmo schema `accounts`, então tudo é atômico.

**Módulo `Creators`:** dono das listas de regiões. Ele tem as entidades de referência `State` e
`Municipality` (código IBGE e nome), com a carga inicial vinda de um snapshot versionado do IBGE.
Não há chamada ao IBGE em tempo de execução. Duas consultas públicas.

**Worker:** handlers dos eventos do outbox do `Accounts` que enviam e-mail (tabela em Contratos e
Fronteiras) e o comando de **provisionamento de administrador** (DP-06):
- é um comando de linha executado pela operação no container do Worker;
- cria a conta `admin` sem senha e dispara o e-mail "defina sua senha", que usa o mesmo fluxo da
  redefinição;
- nenhuma senha passa pelo terminal nem pelos logs.

**Host da API:** recebe a autenticação JWT, a autorização por papel (as constantes já existem em
`Authorization/Roles.cs` e `Policies.cs`), o rate limiter do ASP.NET por IP nas rotas públicas de
`/auth` e `/accounts`, e o **gate de conta**:
- o gate roda depois da autenticação;
- ele chama a fachada pública do `Accounts` e responde `403 ACCOUNTS_ACCOUNT_SUSPENDED` ou
  `403 ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED`;
- três operações ficam liberadas para termos desatualizados: `getCurrentAccount`, `acceptTerms` e
  `logout`.

### Bloco Frontend

**Rotas da web** (públicas em `{WEB_BASE_URL}`; local `http://localhost:3000`):

| Rota | Jornada | Acesso |
|---|---|---|
| `/cadastro` | Escolher papel, cadastro por e-mail ou Google | Visitante |
| `/entrar` e `/entrar/segundo-fator` | Login; desafio, configuração e código do 2FA do admin | Visitante |
| `/confirmar-email?token=…` | Confirmação a partir do e-mail | Pública |
| `/esqueci-senha` e `/redefinir-senha?token=…` | Recuperação e definição de senha | Pública |
| `/termos/[versao]` | Texto dos termos (página estática por versão) | Pública |
| `/termos/aceitar` | Aceite de nova versão | Autenticado com termos pendentes |
| `/anunciante/perfil` | Segmento e região alvo | Anunciante |
| `/criador/boas-vindas` | Placeholder até a CAP-002 | Criador |
| `/admin/contas` e `/admin/contas/[id]` | Consulta, detalhe, suspender e reativar | Admin |

**Sessão:**
- Os tokens ficam num cookie de sessão `HttpOnly`, `Secure` (fora do desenvolvimento) e
  `SameSite=Lax`.
- O conteúdo é **cifrado e autenticado (AES-GCM)** pelo servidor Next.js com `SESSION_SECRET`.
  Não use biblioteca de terceiros para isso.
- O middleware do Next renova o token de acesso perto da expiração (`refreshSession`). Se a
  renovação falhar, o cookie é apagado e a pessoa vai para `/entrar`.
- O papel vem de `getCurrentAccount` e guia o redirecionamento depois do login:
  - anunciante sem perfil vai para `/anunciante/perfil`;
  - criador vai para `/criador/boas-vindas`;
  - admin vai para `/admin/contas`.
- Um `403 ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED` em qualquer chamada leva a `/termos/aceitar`.

**Google:**
- O navegador usa o botão do **Google Identity Services** com o client ID público
  (`NEXT_PUBLIC_GOOGLE_CLIENT_ID`) e recebe o ID token.
- O ID token vai para uma ação de servidor do Next, que chama `googleLogin`.
- Um `422 ACCOUNTS_GOOGLE_SIGNUP_REQUIRED` abre a etapa de papel, maioridade e termos, e a chamada
  é repetida com `signup`.

**Estado:** dados de conta e listas de referência vêm do servidor (Server Components). Os
formulários usam ações de servidor. Não há estado global no cliente.

#### Referência visual

Sem referência visual aprovada. O Impeccable e o Figma entram quando o design de telas começar
(decisão dos sócios). As telas seguem a experiência descrita no PRD.

---

## Mapa de Fatias Verticais

### V-01: Cadastro por e-mail e senha com confirmação

- **Cobre:** RF-01, RF-02, RN-01, RN-02, RN-03, RN-05, RN-06, RN-08 (regra de senha), RN-15.
- **Entrada / gatilho:** `/cadastro` (papel, nome, e-mail, senha, maioridade, termos) →
  `registerAccount`; link do e-mail → `/confirmar-email` → `confirmEmail`.
- **Processamento:**
  - A web lê `getCurrentTerms` para exibir e enviar a versão vigente.
  - O caso de uso valida o formato (400), a maioridade (`ACCOUNTS_ADULT_DECLARATION_REQUIRED`), a
    versão dos termos (`ACCOUNTS_TERMS_VERSION_OUTDATED`) e a regra da senha
    (`ACCOUNTS_PASSWORD_POLICY`).
  - **E-mail novo:** cria `Account`, a credencial e o `TermsAcceptance` e grava
    `contas.conta_criada.v1` no outbox.
  - **E-mail existente:** não cria nada e grava `contas.cadastro_com_email_existente.v1`. A resposta
    é `202` nos dois casos.
  - O handler de `conta_criada` (método `password`) emite o token de confirmação (48 h; invalida os
    anteriores) e envia o e-mail com `{WEB_BASE_URL}/confirmar-email?token=…`.
  - O handler de `cadastro_com_email_existente` envia o aviso, com links para `/entrar` e
    `/esqueci-senha`.
  - `confirmEmail` consome o token (uso único), marca `EmailConfirmed` e grava
    `contas.email_confirmado.v1`.
  - Link inválido leva a pessoa a `/entrar`; o reenvio exige sessão pelo contrato e fica na V-02.
- **Saída observável:** `202`; e-mail entregue (arquivo em `.mail-outbox/` em desenvolvimento);
  `204` na confirmação; `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED` para link usado, expirado ou
  substituído.
- **Evidência / checkpoint:**
  - Teste de integração (Testcontainers) cobrindo: cadastro novo; cadastro duplicado (mesma
    resposta, nenhuma conta nova, evento de aviso gravado); confirmação; link usado ou expirado.
  - Teste de arquitetura sem `WithoutRequiringPositiveResults` nas três regras.
  - Cenário manual com `docker compose up`: cadastrar em `/cadastro`, abrir o link do arquivo em
    `.mail-outbox/` e ver o aviso de e-mail não confirmado sumir.
- **Bloqueado por:** Nenhum (depende da fundação integrada).

### V-02: Entrar, sair e manter a sessão na web

- **Cobre:** RF-05, RN-08 (bloqueio), RN-10 (recusa da conta suspensa no login), RN-15.
- **Entrada / gatilho:** `/entrar` → `login`; middleware do Next → `refreshSession`; "sair" →
  `logout`; páginas logadas → `getCurrentAccount`.
- **Processamento:**
  - `login` consulta o limitador por e-mail: se bloqueado, `429` com `Retry-After`.
  - Verifica a senha: errada ou e-mail inexistente dá `401 ACCOUNTS_INVALID_CREDENTIALS` e conta uma
    falha.
  - Conta suspensa dá `403 ACCOUNTS_ACCOUNT_SUSPENDED`.
  - Papel `admin` recebe `mfaChallenge` (ver V-07).
  - Para os outros papéis, a API emite o JWT (claims: `sub`, `role`) e o token de renovação de uma
    nova família.
  - `refreshSession`: token válido é rotacionado; token já usado revoga a família e devolve
    `401 ACCOUNTS_REFRESH_TOKEN_INVALID`; conta suspensa dá `403`.
  - `logout` revoga o token de renovação informado.
  - O gate de conta passa a valer em todas as rotas autenticadas.
  - `resendEmailConfirmation` (área logada) grava `contas.confirmacao_email_solicitada.v1`; o handler
    emite novo token e invalida o anterior; sem efeito se o e-mail já estiver confirmado. Movido da
    V-01 em 2026-12-06, porque o contrato exige sessão.
- **Saída observável:**
  - A web leva cada papel à sua área.
  - Recarregar a página depois de 15 minutos continua logado (renovação transparente).
  - Sair apaga o cookie.
  - A 6ª tentativa errada em 15 minutos responde `429`, com ou sem conta para o e-mail.
- **Evidência / checkpoint:** testes de integração de login (sucesso, credencial inválida, e-mail
  inexistente com resposta idêntica, bloqueio igual para os dois casos, suspensa); rotação e reuso
  de token de renovação; logout; reenvio que invalida o link anterior. Teste do gate com token válido de conta suspensa → `403`.
- **Bloqueado por:** V-01.

### V-03: Recuperação de senha

- **Cobre:** RF-06, RN-08, RN-15.
- **Entrada / gatilho:** `/esqueci-senha` → `requestPasswordReset`; link → `/redefinir-senha` →
  `resetPassword`.
- **Processamento:**
  - O pedido grava `contas.recuperacao_senha_solicitada.v1` se o e-mail tiver conta. A resposta é
    `202` sempre.
  - O handler emite o token de redefinição (1 h; invalida os anteriores).
  - Conta só com Google recebe o e-mail que orienta a entrar com Google e oferece definir uma senha
    pelo mesmo link.
  - `resetPassword` valida o token e a regra da senha, define a senha, consome o token e **revoga
    todos os tokens de renovação da conta** (encerra as outras sessões).
- **Saída observável:** e-mail com `{WEB_BASE_URL}/redefinir-senha?token=…`; `204`; as sessões
  antigas deixam de renovar.
- **Evidência / checkpoint:** teste de integração cobrindo pedido para e-mail com e sem conta
  (respostas iguais), redefinição válida, token reutilizado e revogação das sessões existentes.
- **Bloqueado por:** V-02.

### V-04: Perfil do anunciante com segmento e região alvo

- **Cobre:** RF-04, RN-12, RN-13, RN-14.
- **Entrada / gatilho:** `/anunciante/perfil` → `listAdvertiserSegments`, `listStates`,
  `listMunicipalities` e `saveAdvertiserProfile`.
- **Processamento:**
  - Segmentos ativos vêm da carga inicial abaixo.
  - Estados e municípios vêm do snapshot do IBGE, no módulo `Creators`.
  - O `Accounts` valida o segmento (`ACCOUNTS_SEGMENT_NOT_AVAILABLE`) e a região: UF e município
    existem e são coerentes com o escopo (`ACCOUNTS_REGION_INVALID`). Para isso, consulta a fachada
    pública do `Creators`, sem ler as tabelas dele.
  - Conta que não é anunciante recebe `403 ACCOUNTS_NOT_ADVERTISER`.
  - O rótulo legível da região é montado na leitura.
- **Saída observável:** o perfil salvo aparece em `getCurrentAccount`. O anunciante sem perfil é
  levado a `/anunciante/perfil` depois do login. A lista não traz categorias proibidas.
- **Evidência / checkpoint:** teste de integração cobrindo os três escopos, município de outra UF
  (422), segmento inativo (422) e criador tentando salvar (403). Teste unitário das invariantes de
  região.
- **Bloqueado por:** V-02.

**Carga inicial de segmentos** (dado configurável: alterado por migração de dados, sem tela no MVP;
aplica a regra de D15 e do PRD):

| id | Nome |
|---|---|
| `food-restaurants` | Restaurantes, bares sem foco em bebida alcoólica e lanchonetes |
| `food-bakery` | Padarias e confeitarias |
| `food-grocery` | Mercados, hortifruti e empórios |
| `fashion-apparel` | Moda e vestuário |
| `fashion-shoes-accessories` | Calçados e acessórios |
| `kids` | Moda e produtos infantis |
| `beauty-noninvasive` | Beleza e estética não invasiva (salões, barbearias, cosméticos) |
| `fitness` | Academias e esportes |
| `wellness` | Bem-estar sem alegação terapêutica (yoga, pilates, massagem relaxante) |
| `home-decor` | Casa e decoração |
| `construction` | Construção e reforma |
| `pets` | Pet shops e serviços para pets |
| `education` | Educação e cursos |
| `tech-electronics` | Tecnologia e eletrônicos |
| `automotive` | Serviços e produtos automotivos |
| `tourism` | Turismo e hospedagem |
| `events-entertainment` | Eventos e entretenimento |
| `professional-services` | Serviços profissionais |
| `gifts-stationery` | Presentes e papelaria |
| `real-estate` | Imóveis |

### V-05: Cadastro e entrada com Google

- **Cobre:** RF-03, RN-01, RN-02, RN-03, RN-05, RN-06, DP-02.
- **Entrada / gatilho:** botão "Continuar com Google" em `/cadastro` e `/entrar` → `googleLogin`.
- **Processamento:**
  - A API valida o ID token pela porta do Google. Inválido dá
    `401 ACCOUNTS_GOOGLE_TOKEN_INVALID`.
  - Procura conta pelo login externo (`sub`) e depois pelo e-mail normalizado.
  - **Encontrou:** liga o Google, se ainda não estiver ligado, marca `EmailConfirmed` (gravando
    `email_confirmado` se mudou), aplica as mesmas regras de suspensão e de papel `admin` do login e
    emite a sessão.
  - **Não encontrou, sem `signup`:** `422 ACCOUNTS_GOOGLE_SIGNUP_REQUIRED`.
  - **Não encontrou, com `signup`:** valida maioridade e termos, cria a conta com e-mail
    confirmado, credencial sem senha e o login externo, e grava `conta_criada.v1` com método
    `google`. Esse evento não dispara e-mail de confirmação.
  - O bloqueio por tentativas não se aplica: não há senha.
- **Saída observável:** primeiro acesso pede papel, maioridade e termos. Os acessos seguintes
  entram direto. Uma conta de e-mail e senha passa a mostrar `loginMethods: [password, google]`.
- **Evidência / checkpoint:** testes de integração com a porta do Google **substituída por fake**
  (ID tokens controlados): primeiro acesso sem e com `signup`; acesso recorrente; ligação a conta
  existente; token inválido; conta suspensa. Cenário manual com client ID de teste do Google em
  `localhost:3000`.
- **Bloqueado por:** V-02.

### V-06: Aceite de nova versão dos termos

- **Cobre:** RF-07, RN-03, RN-04.
- **Entrada / gatilho:** publicação de nova `TermsVersion` vigente (migração de dados) → qualquer
  chamada autenticada → `403 ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED` → `/termos/aceitar` →
  `acceptTerms`.
- **Processamento:**
  - O gate compara a última versão aceita com a vigente.
  - `acceptTerms` só aceita a versão vigente (senão `422 ACCOUNTS_TERMS_VERSION_OUTDATED`), registra
    o aceite e grava `contas.termos_aceitos.v1`.
  - Recusar significa sair: a web oferece "sair", que chama `logout`.
- **Saída observável:** depois de publicada uma nova versão, quem entrar vê o novo texto e só segue
  depois de aceitar. `getCurrentAccount` mostra `terms.upToDate`.
- **Evidência / checkpoint:** teste de integração cobrindo: publicar versão nova; chamada bloqueada;
  as três operações liberadas funcionam; aceite libera. Cenário manual com uma segunda versão de
  teste.
- **Bloqueado por:** V-02.

### V-07: Acesso do administrador com segundo fator

- **Cobre:** RF-08, RN-01, RN-09.
- **Entrada / gatilho:** comando de provisionamento no Worker; e-mail "defina sua senha" →
  `/redefinir-senha`; `/entrar` → `login` → `/entrar/segundo-fator` → `enrollMfa` (primeiro acesso)
  e `verifyMfa`.
- **Processamento:**
  - O provisionamento cria `Account` com papel `admin`, `EmailConfirmed`, credencial sem senha e
    aceite da versão vigente dos termos (registrado como aceite operacional), e grava
    `contas.recuperacao_senha_solicitada.v1`.
  - `login` com senha correta cria um `MfaChallenge` (5 min, até 5 tentativas). `enrollmentRequired`
    é verdadeiro enquanto o 2FA não estiver habilitado.
  - `enrollMfa` gera a chave do autenticador e devolve a `otpauth://` com o emissor `InflueConnect`.
    Se o 2FA já estiver habilitado, `422 ACCOUNTS_MFA_ALREADY_ENROLLED`.
  - `verifyMfa` valida o código TOTP: no primeiro acesso habilita o 2FA, consome o desafio e emite
    a sessão. Código errado dá `401 ACCOUNTS_MFA_CODE_INVALID`. Esgotar as tentativas invalida o
    desafio (`422`).
  - A área `/admin` exige papel `admin`. As rotas `/admin/*` da API exigem a policy `RequireAdmin`.
    Não existe papel `admin` no cadastro.
- **Saída observável:** o admin configura o autenticador lendo o QR code gerado na web a partir da
  `otpauthUri` e entra só com o código. Anunciante ou criador em `/admin` recebe 403.
- **Evidência / checkpoint:** teste de integração cobrindo provisionamento, desafio no login,
  enrollment, verify com código gerado a partir da chave, código errado, esgotamento de tentativas e
  403 para outros papéis. Cenário manual com um aplicativo autenticador real.
- **Bloqueado por:** V-03 (a definição de senha usa a redefinição).

### V-08: Gestão de contas pelo administrador

- **Cobre:** RF-09, RN-10, RN-11.
- **Entrada / gatilho:** `/admin/contas` → `listAccountsAdmin`; `/admin/contas/[id]` →
  `getAccountAdmin`, `suspendAccount` e `reactivateAccount`.
- **Processamento:**
  - Lista paginada com filtros por papel, situação e e-mail (contém, sem diferenciar maiúsculas).
  - Suspender exige motivo e conta ativa e proíbe a própria conta
    (`ACCOUNTS_CANNOT_SUSPEND_SELF`, `ACCOUNTS_ALREADY_SUSPENDED`). Registra a `AdminAction`, revoga
    todos os tokens de renovação da conta e grava `contas.conta_suspensa.v1`. O handler envia o
    e-mail de aviso.
  - Reativar registra a ação e grava `contas.conta_reativada.v1`, com e-mail de aviso.
  - O gate de conta torna a suspensão imediata também para tokens de acesso ainda válidos.
- **Saída observável:** a pessoa suspensa perde o acesso na próxima requisição e recebe o e-mail. O
  detalhe mostra o histórico de ações.
- **Evidência / checkpoint:** teste de integração cobrindo filtros e paginação; suspensão (token de
  acesso existente passa a receber 403, renovação recusada, evento gravado); suspender sem motivo
  (400) e a si mesmo (422); reativação.
- **Bloqueado por:** V-07.

---

## Contratos e Fronteiras

### Mapeamento do contrato de API

Endpoints, schemas, autenticação, paginação e erros vivem no `api-contract.yaml`. Todas as
operações abaixo ficam no módulo `Accounts`, exceto as de regiões (`Creators`).

| operationId | Fatia | Caso de uso / origem |
|---|---|---|
| `registerAccount` | V-01 | Registrar conta |
| `confirmEmail` | V-01 | Confirmar e-mail |
| `resendEmailConfirmation` | V-02 | Solicitar reenvio (exige sessão) |
| `getCurrentTerms` | V-01 | Consultar termos vigentes |
| `login`, `refreshSession`, `logout`, `getCurrentAccount` | V-02 | Entrar; renovar; sair; consultar conta atual |
| `requestPasswordReset`, `resetPassword` | V-03 | Solicitar e efetivar redefinição |
| `listAdvertiserSegments`, `saveAdvertiserProfile` | V-04 | Listar segmentos; salvar perfil |
| `listStates`, `listMunicipalities` | V-04 | Consultas de referência do `Creators` |
| `googleLogin` | V-05 | Entrar ou cadastrar com Google |
| `acceptTerms` | V-06 | Aceitar termos |
| `enrollMfa`, `verifyMfa` | V-07 | Configurar e verificar 2FA |
| `listAccountsAdmin`, `getAccountAdmin`, `suspendAccount`, `reactivateAccount` | V-08 | Consultar, detalhar, suspender e reativar |

**Validações além do contrato:**

| operationId | Regra | Camada |
|---|---|---|
| `registerAccount`, `resetPassword` | Senha diferente do e-mail (o contrato só fixa o tamanho) | Application (validação) |
| `saveAdvertiserProfile` | Município pertence à UF; `stateCode` obrigatório em `state` e `municipality`; município só em `municipality` | Domain (região alvo) + fachada do `Creators` |
| `suspendAccount` | Não suspender a si mesmo; só conta ativa | Domain |
| `login`, `verifyMfa` | Limite de tentativas por e-mail e por desafio | Application |
| Gate (todas as autenticadas) | Conta ativa; termos em dia, exceto as três operações liberadas | Host da API via fachada do `Accounts` |

**Falha → resposta HTTP:** as falhas de regra são `Result` com o `code` do contrato. Os
`ACCOUNTS_*` estão listados no `api-contract.md`. A conversão para `422` já existe em
`ResultExtensions.ToProblemResult`. Os casos `401`, `403` e `429` precisam de um `ErrorType`
correspondente (ver Decisões Técnicas, TD-07).

### Eventos internos do `Accounts` (outbox, sem broker)

Contrato público do módulo, no projeto `InflueConnect.Accounts.Contracts`. Tipo do evento no
formato `contas.<evento>.v1`. **Payload só com identificadores e enums**: nenhum e-mail, nome,
token ou motivo de suspensão (LGPD; o outbox guarda o payload em texto, ver Riscos). Todos herdam
`EventId` e `OccurredOn` de `IntegrationEvent`.

| Evento | Payload | Produzido em | Consumidores nesta entrega | Visibilidade |
|---|---|---|---|---|
| `contas.conta_criada.v1` | `accountId`, `role`, `method` (password ou google) | V-01, V-05 | `Accounts` (e-mail de confirmação se `password`) | Público |
| `contas.email_confirmado.v1` | `accountId` | V-01, V-05 | — | Público |
| `contas.termos_aceitos.v1` | `accountId`, `version` | V-06 | — | Público |
| `contas.conta_suspensa.v1` | `accountId` | V-08 | `Accounts` (e-mail de aviso) | Público (CAP-002 e CAP-004 vão ocultar a vitrine) |
| `contas.conta_reativada.v1` | `accountId` | V-08 | `Accounts` (e-mail de aviso) | Público |
| `contas.cadastro_com_email_existente.v1` | `accountId` | V-01 | `Accounts` (aviso ao dono) | Interno do módulo |
| `contas.confirmacao_email_solicitada.v1` | `accountId` | V-01 | `Accounts` (novo token e e-mail) | Interno do módulo |
| `contas.recuperacao_senha_solicitada.v1` | `accountId` | V-03, V-07 | `Accounts` (token e e-mail) | Interno do módulo |

**Entrega e falha:** os handlers são idempotentes por `EventId`. Uma falha no envio de e-mail fica
no outbox com nova tentativa e backoff (comportamento da fundação). Reenviar um e-mail de token
emite um token novo, que invalida o anterior, então uma entrega duplicada não deixa dois links
válidos.

### Percurso de credenciais e dados sensíveis

| Dado | Criado | Trafega / copiado | Persistido | Descartado |
|---|---|---|---|---|
| Senha | Navegador | TLS → servidor Next (ação) → API | Só o hash do Identity (`accounts`) | Nunca logada; o corpo da requisição não é logado |
| Token de acesso (JWT) | API | API → Next (cookie cifrado) e mobile (armazenamento seguro) | Não | Expira em 15 min |
| Token de renovação | API | Igual ao de acesso | Hash SHA-256 com família | Rotação, logout, suspensão, redefinição de senha |
| Token de confirmação ou redefinição | Handler do Worker, na hora do envio | Corpo do e-mail (Resend) → URL da web → corpo do POST | Hash, propósito e expiração | Uso único; substituído pelo próximo; expira (48 h / 1 h) |
| Desafio 2FA | API | Resposta do login → web (memória da ação de servidor) | Hash, expiração e tentativas | Uso único; 5 min |
| Chave TOTP | Identity | Só na resposta do `enrollMfa` (QR na web) | Tabela de tokens do Identity (texto, ver Riscos) | Substituída num novo enrollment |
| ID token do Google | Google, no navegador | Navegador → Next → API | Não | Descartado depois da validação |
| E-mail e nome | Navegador | API; destinatário no Resend | `accounts`; nunca no outbox, logs ou Sentry | Exclusão: PRD de direitos do titular |

Os tokens na URL (`?token=`) são lidos pela página e enviados por POST na hora. Essas páginas usam
`Referrer-Policy: no-referrer`, e a URL com `token` não entra nos traces: o filtro de URL da
observabilidade precisa remover a query nessas rotas, na web e na API.

### Interfaces entre fatias ou módulos

- **Fachada pública `IAccountsModuleContract`** (hoje é só um marcador, em
  `src/Modules/Accounts/InflueConnect.Accounts.Contracts/IAccountsModuleContract.cs`). Passa a
  expor a consulta do **estado de acesso da conta** (papel, situação, e-mail confirmado, termos em
  dia), consumida pelo gate do host e pelas capacidades que aplicam a RN-07 (CAP-002, CAP-005 e
  CAP-006 respondem `ACCOUNTS_EMAIL_NOT_CONFIRMED`).
- **Fachada pública `ICreatorsModuleContract`** (hoje também é marcador, em
  `src/Modules/Creators/InflueConnect.Creators.Contracts/ICreatorsModuleContract.cs`). Passa a
  expor a validação de UF e município e o rótulo da região, consumidos pelo `Accounts` na V-04.
  Essa junta está declarada no Domain Map: o dono da lista é a Vitrine.

---

## Arquivos a Modificar e a Referenciar

### A modificar

| Caminho | Fatia | Alteração |
|---|---|---|
| `src/InflueConnect.Api/ExceptionHandlers/GlobalExceptionHandler.cs` | V-01 | Os `code` genéricos (`VALIDATION_ERROR`, `UNEXPECTED_ERROR`) passam a usar o prefixo do módulo da rota (TD-07) |
| `src/InflueConnect.Api/Extensions/ErrorHandlingExtensions.cs` | V-01 | Mesmo prefixo no `UNEXPECTED_ERROR` padrão; `401` e `403` do pipeline de autorização com `code` |
| `src/InflueConnect.Api/ApiModels/Responses/ResultExtensions.cs` | V-02 | Mapear `ErrorType` de não autenticado, proibido e excesso de tentativas para 401, 403 e 429 (com `Retry-After`) |
| `src/InflueConnect.SharedKernel/Results/ErrorType.cs` | V-02 | Novos tipos de erro correspondentes |
| `src/InflueConnect.Api/Program.cs` e `Extensions/PipelineExtensions.cs` | V-02 | Autenticação JWT, autorização, rate limiter e gate de conta, nessa ordem, antes de `MapApiEndpoints` |
| `src/InflueConnect.Api/Extensions/ModulesExtensions.cs` | V-01, V-04 | Mapear os endpoints do `Accounts` e as consultas de regiões do `Creators` no grupo `/api/v1`, cada grupo com a metadata do prefixo de erro do módulo |
| `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` | V-01 | Registrar o Identity no `AccountsDbContext`, as portas e os endpoints (`MapAccountsModule` hoje é vazio) |
| `src/Modules/Accounts/InflueConnect.Accounts.Contracts/IAccountsModuleContract.cs` | V-02 | Consulta do estado de acesso; eventos públicos |
| `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs` | V-04 | Registrar e mapear as consultas de regiões |
| `src/Modules/Creators/InflueConnect.Creators.Contracts/ICreatorsModuleContract.cs` | V-04 | Validação e rótulo de região |
| `src/InflueConnect.Worker/Program.cs` | V-01, V-07 | Handlers de e-mail do `Accounts`; ponto de entrada do comando de provisionamento de admin |
| `tests/InflueConnect.ArchitectureTests/ConventionTest.cs:18`, `:34` e `LayerDependencyTest.cs:86` | V-01 | Remover `WithoutRequiringPositiveResults` (pendência registrada pela fundação) |
| `docker-compose.yml` e `.env.example` | V-01, V-02, V-05 | `Auth__Jwt__*`, `App__WebBaseUrl`, `Email__From`, `Email__Mode` (file ou resend), `Google__ClientIds`, `SESSION_SECRET`, `NEXT_PUBLIC_GOOGLE_CLIENT_ID`, `API_BASE_URL`; volume ou pasta `.mail-outbox` em desenvolvimento |
| `.gitignore` | V-01 | `.mail-outbox/` |
| `.github/workflows/ci.yml` | V-01 | Job de lint do contrato (`spectral lint work/**/api-contract.yaml`), como recomenda a skill de contrato |
| `web/src/app/page.tsx`, `web/src/app/layout.tsx` | V-01, V-02 | Entradas para cadastro e login; cabeçalho de sessão |

### A referenciar (não alterar)

| Caminho | Por que consultar |
|---|---|
| `src/InflueConnect.Infra.Persistence/Outbox/*` | Como gravar no outbox na mesma transação e como registrar handlers (`IntegrationEventRegistry`, `InProcessIntegrationEventDispatcher`) |
| `src/InflueConnect.SharedKernel/SeedWork/IntegrationEvent.cs` | Base dos eventos |
| `src/InflueConnect.Api/Authorization/Roles.cs`, `Policies.cs` | Nomes de papéis e policies |
| `src/InflueConnect.Infra.Observability/*` | Filtro de PII do Sentry e do OTel, que precisa cobrir a query `token` |
| `docs/foundation/notes.md` | Divergências baseline × skill `dotnet` já decididas |
| `.claude/skills/dotnet/` | Padrão do time para camadas, casos de uso, endpoints, EF, testes |
| `work/cap-001-cadastro-acesso/api-contract.yaml` | Fonte dos schemas e `code` |

---

## Análise de Impacto

| Componente | Tipo | Impacto e risco | Ação requerida |
|---|---|---|---|
| Pipeline do host da API | Modificado | Autenticação, rate limiter e gate passam a valer para todos os módulos. Endpoints futuros nascem protegidos por padrão | Os endpoints públicos declaram acesso anônimo de forma explícita |
| `GlobalExceptionHandler` | Modificado | O `code` muda de genérico para prefixado por módulo. Nenhum consumidor existe ainda | TD-07 |
| Schema `accounts` | Novo conteúdo | Tabelas do agregado, do Identity e dos tokens | Migração do módulo |
| Schema `creators` | Novo conteúdo | Tabelas de referência UF e município com cerca de 5.600 linhas de carga | Migração com o snapshot do IBGE |
| CAP-002, CAP-005, CAP-006 | Consumidores futuros | Dependem da fachada do estado de acesso e de `ACCOUNTS_EMAIL_NOT_CONFIRMED` | Mudar a fachada passa a ser mudança de contrato |
| Termos de uso | Dependência externa | O texto depende da validação jurídica (OD8) | Publicar um texto provisório como versão `2026-12-01` |

---

## Riscos e Preocupações

| Preocupação | Local (`arquivo:linha`) | Impacto | Mitigação |
|---|---|---|---|
| `code` genérico sem prefixo do módulo | `src/InflueConnect.Api/ExceptionHandlers/GlobalExceptionHandler.cs:97`, `:111`; `src/InflueConnect.Api/Extensions/ErrorHandlingExtensions.cs:26` | Respostas fora do contrato (`ACCOUNTS_VALIDATION_ERROR`, `ACCOUNTS_INTERNAL_ERROR`) | TD-07 na V-01 |
| Regras de arquitetura relaxadas na Fase 0 | `tests/InflueConnect.ArchitectureTests/ConventionTest.cs:18`, `:34`; `LayerDependencyTest.cs:86` | As regras não verificariam os primeiros casos de uso e endpoints | Remover na V-01 |
| Pipeline sem autenticação nem limites | `src/InflueConnect.Api/Extensions/PipelineExtensions.cs:9-12` | Rotas novas ficariam abertas | V-02 adiciona a autenticação, o limitador e o gate antes de `MapApiEndpoints` |
| Payload do outbox em texto puro | `src/InflueConnect.Infra.Persistence/Outbox/OutboxMessage.cs:11` | Dado pessoal ou token no evento ficaria no banco e nos backups | Eventos só com identificadores; tokens gerados no handler, na hora do envio |
| `OccurredOn` com `DateTime.UtcNow` direto | `src/InflueConnect.SharedKernel/SeedWork/IntegrationEvent.cs:6` | Testes de expiração ficariam dependentes do relógio | A expiração de tokens e desafios usa `TimeProvider` injetado. O evento continua como está |
| Chave TOTP gravada em texto pelo Identity | Tabela de tokens do Identity (a criar) | Vazamento do banco expõe o segundo fator dos admins | Backups cifrados (ADR-002), acesso ao banco restrito. Cifrar a coluna fica como melhoria se o número de admins crescer |
| Contador de tentativas em memória | Porta de limite de tentativas (a criar) | Reiniciar a API zera os contadores; com várias instâncias, cada uma conta separado | Aceito pela premissa de instância única do baseline. Passa a ser distribuído quando houver escala horizontal |
| Token na URL dos e-mails | Rotas `/confirmar-email` e `/redefinir-senha` | Vazamento por Referer, histórico ou traces | `no-referrer`, POST imediato, uso único, validade curta e query removida dos traces |
| Validação do ID token do Google | Porta de verificação do Google (a criar) | **Incerto:** a biblioteca (`Google.Apis.Auth`, `GoogleJsonWebSignature.ValidateAsync`) não foi conferida na documentação nesta etapa | Conferir na implementação. Requisitos fixos: assinatura, `iss`, `aud` ∈ client IDs, `exp`, `email_verified` |

---

## Decisões Técnicas

- **TD-01 — Domínio `Account` separado da credencial do Identity.**
  - Racional: a skill `dotnet` proíbe infraestrutura no domínio. O Identity resolve hash, login
    externo e TOTP sem reinventar criptografia.
  - Trade-offs: duas representações com o mesmo Id, sincronizadas na mesma transação.
  - Rejeitadas: usar `IdentityUser` como agregado (domínio preso ao Identity); `MapIdentityApi`
    (o formato não atende o contrato aprovado nem a RN-15).

- **TD-02 — JWT de 15 min e token de renovação opaco de 30 dias, rotacionado e com detecção de
  reuso por família.**
  - Racional: o mobile precisa de token. A rotação limita o dano de um vazamento.
  - Trade-offs: uma tabela de tokens e a revogação explícita em suspensão e redefinição.
  - Rejeitadas: token de acesso longo (suspensão lenta); bearer token opaco do Identity (sem
    controle de família).
  - A chave de assinatura (HMAC) vem de `Auth__Jwt__SigningKey`, segredo do ambiente.

- **TD-03 — Tokens de uso único próprios** (confirmação, redefinição, desafio 2FA), aleatórios e
  guardados como hash por propósito.
  - Racional: o provedor padrão do Identity não invalida o token anterior ao emitir outro sem trocar
    o security stamp. Isso violaria "só o link mais recente vale" ou derrubaria as sessões.
  - Trade-offs: mais uma tabela e o expurgo dos expirados.

- **TD-04 — Gate de conta por requisição** (ver Resumo Executivo).
  - Rejeitada: confiar só na expiração do JWT, que contradiz RN-10 "na hora".

- **TD-05 — E-mail pelo outbox, com token gerado no handler.**
  - Racional: o cadastro não falha se o provedor de e-mail cair; o outbox não guarda segredo.
  - Trade-offs: o e-mail chega com o atraso do polling do Worker (segundos).

- **TD-06 — Envio em desenvolvimento grava arquivo em `.mail-outbox/`** em vez de chamar o Resend.
  - Racional: dá para rodar localmente sem conta nem chave, e nenhum e-mail vai para log.
  - Produção usa o Resend (`AddResend`, `IResend.EmailSendAsync`, conferido na documentação da SDK).

- **TD-07 — Prefixo de `code` pelo módulo da rota.**
  - Cada grupo de endpoints declara o prefixo do módulo como metadata, e o tratamento global de
    exceção, a validação e as respostas `401` e `403` do pipeline leem essa metadata. O padrão fora
    de módulo é `API_`.
  - Racional: o baseline exige `code` prefixado pelo módulo, e o tratamento atual é genérico.
  - O conflito com o contrato (regiões usando `ACCOUNTS_`) foi resolvido emendando o contrato para
    a versão 1.0.1.

- **TD-08 — Sessão web em cookie cifrado com AES-GCM pelo servidor Next**, sem biblioteca de sessão.
  - Racional: não existe skill de stack para a web, e as primitivas nativas do Node bastam.
  - Rejeitada: tokens em `localStorage` (expostos a XSS).

- **TD-09 — Carga de regiões por snapshot do IBGE versionado no repositório.**
  - Racional: sem dependência de rede no boot nem nos testes.
  - Trade-offs: atualizar quando o IBGE criar municípios, o que é raro.

Nenhuma dessas decisões estabelece convenção para outras features além da TD-07, que já decorre do
baseline. Nenhuma ADR nova.

---

## Verificação

- **Cenários críticos não óbvios:**
  - mesma resposta, mesmo status e tempo de resposta semelhante para e-mail com e sem conta
    (cadastro, login, recuperação), já que a diferença de tempo também revela contas;
  - reuso de token de renovação revoga a família;
  - token de acesso válido de conta suspensa recebe 403;
  - reenviar confirmação invalida o link anterior;
  - corrida de dois cadastros simultâneos com o mesmo e-mail (índice único → um vence, o outro
    responde `202` sem criar).
- **Dados ou ambiente especiais:**
  - Testcontainers Postgres (já na fundação);
  - fake da porta do Google;
  - fake da porta de e-mail que captura as mensagens no teste;
  - `TimeProvider` falso para as expirações;
  - geração de código TOTP no teste a partir da chave devolvida no enrollment.
- **Observabilidade além do padrão:**
  - contadores de negócio `accounts.signups` (por papel e método), `accounts.email_confirmations` e
    `accounts.logins` (sucesso, falha e bloqueio);
  - nenhum atributo com e-mail;
  - remoção da query `token` dos traces.
- **Verificação dos contratos:**
  - testes de integração que conferem o status e o `code` de cada `operationId` contra o
    `api-contract.yaml`;
  - lint Spectral do contrato no CI.

---

## Questões em Aberto

Decisão bloqueante resolvida em 2026-12-05: **opção (a)**. O contrato foi para a versão 1.0.1:
regiões com prefixo `CREATORS_` (`CREATORS_STATE_NOT_FOUND`, `CREATORS_INTERNAL_ERROR`) e
`Problem.code` com padrão `^(ACCOUNTS|CREATORS)_[A-Z_]+$`. A TD-07 vale sem exceção.

Não bloqueantes:

- [ ] Texto provisório dos termos (versão `2026-12-01`) até a validação jurídica (OD8). Quem
  responde: sócios. Impacto: o lançamento, não o desenvolvimento.
- [ ] Domínio remetente dos e-mails (`Email__From`) e configuração do domínio no Resend. Quem
  responde: sócios, junto com as contas externas da fundação. Impacto: o envio real fora do
  desenvolvimento.
- [ ] Client IDs do Google (web; MAUI depois). Quem responde: sócios. Impacto: o cenário manual da
  V-05, já que os testes usam o fake.

---

## Architecture Decision Records

- [ADR-001: Monólito modular em .NET com API única](../../docs/adr/adr-001.md): módulos
  `Accounts` e `Creators`, comunicação por fachada e outbox, Worker para os e-mails.
- [ADR-002: Containers e VPS](../../docs/adr/adr-002.md): configuração por ambiente e envio de
  e-mail trocável (arquivo ou Resend).
- [ADR-003: Identidade própria com ASP.NET Core Identity](../../docs/adr/adr-003.md): **conforme.**
  Esta spec detalha a ADR (token de acesso e de renovação, 2FA TOTP, cookie na web) sem
  contradizê-la.
