# Revisão Full do PRD — CAP-001 Cadastro e acesso: endurecimento

Run: run.DdSMTbHa

- **Modo:** full (tentativa 1)
- **Branch:** `feat/cap-001-endurecimento`
- **base_ref:** `5f83eb8cb2548350806004fcf93a85e5589580bf` (`origin/main`)
- **target_ref:** `origin/main` (`5f83eb8cb2548350806004fcf93a85e5589580bf`)
- **validated_commit:** `2935534a959652b29107aafecbbe2f8ae07e4421`
- **validated_tree:** `4ee5b0307bea152f5eec0a0cbd519bc11801fd6f`
- **Estabilidade da árvore:** `HEAD`, árvore e `git status --porcelain` (`M work/cap-001-endurecimento/run-state.json`) permaneceram idênticos antes e depois da revisão e do sensor.
- **Bloqueantes:** 2
- **Recomendações:** 8 (3 remanescentes das reviews 1.0–4.0 + 5 novas)
- **Veredito:** FULL VALIDATION REPROVADA

---

## Matriz de evidência por componente (CI + Proxy)

Fonte principal: `.github/workflows/ci.yml` (sem workflows reutilizáveis externos). Todos os passos reproduzíveis de PR foram executados localmente sobre `2935534a959652b29107aafecbbe2f8ae07e4421`.

| Componente | Fonte | Passos obrigatórios e limites | Comando executado | Exit | Resultado |
|---|---|---|---|---:|---|
| Backend (.NET 10) | `ci.yml` job `backend` | Restore tools/solution, build (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `BannedSymbols.txt`, `TsgCheckBannedPackages`), suíte completa, migrations pendentes e imutáveis | `dotnet tool restore` / `dotnet restore InflueConnect.slnx` / `dotnet build InflueConnect.slnx --no-restore --configuration Debug` | 0 | 0 warnings, 0 errors |
| Backend (.NET 10) | `ci.yml` job `backend` | Suíte agregada (Unit, Architecture, Integration, EndToEnd) | `dotnet test InflueConnect.slnx --no-build --configuration Debug` | 0 | 268/268 passaram (0 falhas, 0 pulados) |
| Backend (.NET 10) | `ci.yml` job `backend` | Sem pendências de modelo nos 9 `DbContext`s | `bash scripts/db/check-pending-migrations.sh` | 0 | 9 DbContexts sem alterações pendentes |
| Backend (.NET 10) | `ci.yml` job `backend` (PR) | Migrations da base preservadas | `BASE_REF=5f83eb8cb2548350806004fcf93a85e5589580bf bash scripts/ci/check-migrations-immutable.sh` | 0 | Nenhuma migration da base alterada |
| Web (Next.js) | `ci.yml` job `web` | `npm ci`, lint, typecheck, build de produção (sem runner de testes automatizados em `web/package.json`) | `cd web && npm ci --ignore-scripts` / `npm run lint` / `npm run typecheck` / `npm run build` | 0 | 426 pacotes, ESLint 0 erros, `tsc` 0 erros, Next.js 16.5.0 build OK (18 rotas) |
| Contrato OpenAPI | `ci.yml` job `contracts` | Spectral `--fail-severity=error` sobre `work/**/api-contract.yaml` (contrato 1.0.1 congelado em `contracts.md`) | `npx --yes @stoplight/spectral-cli lint 'work/**/api-contract.yaml' --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` | 0 | 0 erros, 1 warning pré-existente (`regions/.../municipalities`) |
| Docker & Compose | `ci.yml` job `docker` | Validação dos 3 Compose (local, deploy `--profile migrate`, proxy) + build das 4 imagens | `docker compose config --quiet`; `deploy/docker-compose.deploy.yml --profile migrate config --quiet`; `deploy/docker-compose.proxy.yml config --quiet`; `docker build` de `api`, `worker`, `web`, `migrator` | 0 | 3 Compose válidos; 4 imagens construídas sem erros |
| Proxy (Caddy 2) | `docs/foundation/plataforma.md` / `1_task.md` | Validação sintática e estrutural de `deploy/proxy/Caddyfile` com certificado TLS descartável | `docker run --rm -e APP_DOMAIN=example.invalid ... caddy:2-alpine caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile` | 0 | `Valid configuration` |
| Qualidade diff | — | Espaços em branco/conflitos | `git diff --check 5f83eb8cb2548350806004fcf93a85e5589580bf..HEAD` | 0 | Limpo |

**Passos não reproduzíveis localmente (classificados fora do espelho completo do CI):**
- `publish-images` (`ci.yml:162-229`): requer evento `push` na `main`, variável `DEPLOY_ENABLED == 'true'` e credenciais GHCR.
- `deploy-homolog` (`ci.yml:231-258`): requer ambiente `homolog`, segredos SSH da VPS e imagem publicada no GHCR.
- SonarCloud Quality Gate (`tasks.md:56`): serviço externo, não executável localmente.
- Contas externas (Resend, Google OAuth, Sentry real): verificadas com fakes/adaptadores controlados conforme contexto da chamada (não é bloqueio).

---

## Sensor de discriminação (8 mutações comportamentais em worktree isolado)

Executado em `git worktree add --detach` temporário fora da árvore real (removido ao final; `HEAD` e `git status` confirmados inalterados).

| ID | Fatia / Critério | Arquivo e linha | Mutação comportamental | Suíte focalizada | Exit | Resultado |
|---|---|---|---|---|---:|---|
| M1 | H-1 / RF-10 (fail-closed) | `src/InflueConnect.Api/Extensions/ForwardedHeadersExtensions.cs:26` | Sempre habilita `ForwardedHeaders.XForwardedFor` mesmo com `TrustedProxies` vazio | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** (1/3 falhou) |
| M2 | H-1 / RF-11 (ordem pipeline) | `src/InflueConnect.Api/Extensions/PipelineExtensions.cs:16-17` | Inverte `UseRateLimiter()` para depois de `UseMiddleware<AccountGate>()` | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** (1/3 falhou) |
| M3 | H-1 / RF-10 (lockout por origem) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:90` | Remove `Hash(origin)` da chave de lockout | `EndToEnd=Accounts - Hardening Origin Lockout` | 2 | **Morto** (2/2 falharam) |
| M4 | H-2 / RF-12 (reset encerra acesso) | `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/ResetPassword/ResetPassword.cs:60` | Remove `account.RotateSessionVersion(now)` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** (1/6 falhou) |
| M5 | H-2 / RF-14 (limite 2FA) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/MfaAttempts.cs:12` | Altera `FailureLimit` de `10` para `11` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** (2/6 falharam) |
| M6 | H-3 / RF-16 (retry Resend) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsEmailExtensions.cs:46` | Desabilita predicado `/emails` no retry | `Integration=Accounts - Hardening Robustness` | 2 | **Morto** (2/2 falharam) |
| M7 | H-3 / RF-18 (404 admin) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:115` | Troca código `ACCOUNTS_NOT_FOUND` para `ACCOUNTS_WRONG_CODE` | `EndToEnd=Accounts - Hardening Robustness` | 2 | **Morto** (1/1 falhou) |
| M8 | H-4 / RF-19 (Sentry case-insensitive) | `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:25` | Troca `OrdinalIgnoreCase` para `Ordinal` | `Integration=Observability - Privacy` | 2 | **Morto** (2/2 falharam) |

**Resultado do sensor:** 8/8 mutantes mortos (0 sobreviventes). Limitação declarada: o frontend Next.js não possui suíte automatizada de testes; a cobertura comportamental da web baseia-se em revisão estática, build/typecheck e cenários manuais/Playwright registrados na task 3.0.

---

## Cadeia de confiança de origem e rastreabilidade

- **Cadeia Cloudflare → Caddy → Web → API:**
  - `deploy/proxy/Caddyfile:9-10,54-57`: as 15 faixas IPv4 e 7 faixas IPv6 batem com a lista oficial do Cloudflare; `trusted_proxies static` + `client_ip_headers CF-Connecting-IP` + `header_up X-Forwarded-For {client_ip}` / `header_up X-Real-IP {client_ip}` sobrescrevem cabeçalhos forjados e ignoram `CF-Connecting-IP` de origens fora do Cloudflare.
  - `web/src/app/accounts-api.ts:24-28`, `web/src/proxy.ts:20,36`, `web/src/app/refresh-session.ts:23`: no Next.js 16.5.0 (`base-server.js:620`, `??=`), a igualdade `x-forwarded-for === x-real-ip` distingue o valor do Caddy de conexões diretas locais; em local sem proxy, nenhum cabeçalho é encaminhado.
  - `src/InflueConnect.Api/Extensions/ForwardedHeadersExtensions.cs:10-29`: limpa `KnownProxies` (incluindo loopback padrão) e `KnownIPNetworks`, aplica `ForwardedHeaders.None` quando `Network:TrustedProxies` está vazio (fail-closed, TD-H2), limita a `ForwardLimit = 1` (TD-H1), valida CIDRs com `ValidateOnStart()`.
  - `docker-compose.yml:35` e `.env.example:65` mantêm `Network__TrustedProxies` vazio; `deploy/docker-compose.deploy.yml:65` e `deploy/.env.deploy.example:62` definem `172.16.0.0/12,192.168.0.0/16,10.0.0.0/8` (redes internas sem portas expostas em `api` nem `web`).
  - `PipelineExtensions.cs:11-17`: `UseForwardedHeaders` → `UseExceptionHandler` → `UseRouting` → `UseAuthentication` → `UseAuthorization` → `UseRateLimiter` → `UseMiddleware<AccountGate>` (RN-21 atendida).
- **Rastreabilidade de specs e contrato 1.0.1:** RF-10 a RF-19, RN-16 a RN-22, DP-07/DP-08, TD-H1 a TD-H4, ADR-003 e ADR-004 estão implementados e cobertos individualmente — porém a revisão integrada identificou **2 defeitos bloqueantes de interação entre tasks** (Task 1.0 × Task 4.0 e Task 2.0 × Task 3.0), detalhados abaixo.

---

## Bloqueantes (2)

### 1. Vazamento do endereço IP real do usuário para o Sentry via `Request.Headers` (interação Task 1.0 × Task 4.0)

- **Locais:**
  - `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:25-30`, `:163-183`
  - `deploy/proxy/Caddyfile:54-57`, `:86-88`, `:108-110`
- **Requisitos descumpridos:** `prd.md:48,285` (*"Nenhum dado pessoal em logs, traces ou erros"*) e `techspec.md:194` (*"Endereço de origem (IP) — Lido pelo limitador em memória, só como chave de contagem, e expirado com a janela. **Nunca vai para logs, traces ou eventos**."*).
- **Causa e evidência empírica:**
  - O Caddy envia `X-Forwarded-For: {client_ip}` e `X-Real-IP: {client_ip}` aos upstreams da API (`Caddyfile:55-56`) e deixa `CF-Connecting-IP` recebido do Cloudflare passar sem remoção (embora os próprios logs do Caddy apaguem esses cabeçalhos em `Caddyfile:43-47`).
  - Na API, `ForwardedHeadersMiddleware` (`ForwardedHeaders.XForwardedFor`, `ForwardLimit = 1`) consome apenas o último salto de `X-Forwarded-For` (e grava `X-Original-For`), deixando `X-Real-IP` e `CF-Connecting-IP` (além de `X-Forwarded-For` quando o peer não é confiável ou há múltiplos saltos) em `HttpContext.Request.Headers`.
  - `ObservabilityExtensions.ScrubRequest` remove apenas `Authorization`, `Cookie` e `Referer`.
  - **Reproduzido empiricamente** em host real com `AddObservabilityConfiguration` + `UseForwardedHeaders()` (`KnownIPNetworks = 192.0.2.0/24`, `ForwardLimit = 1`, `SendDefaultPii = false`) recebendo requisição de `192.0.2.1` com `X-Forwarded-For`, `X-Real-IP` e `CF-Connecting-IP = 198.51.100.42`: o JSON efetivamente serializado ao transporte do Sentry incluiu:
    `{"headers":{"X-Real-IP":"198.51.100.42","CF-Connecting-IP":"198.51.100.42","Host":"localhost","X-Original-For":"192.0.2.1:0"},...}`
- **Correção esperada:**
  - Incluir `"X-Forwarded-For"`, `"X-Real-IP"`, `"CF-Connecting-IP"`, `"True-Client-IP"`, `"Forwarded"` e `"X-Original-For"` em `SensitiveRequestHeaders` (`ObservabilityExtensions.cs:25-30`, case-insensitive) e cobrir no `SentryPrivacyTest.cs` (eventos e transações, incluindo exercício de requisição HTTP real).
  - Em `deploy/proxy/Caddyfile` (`upstream_client_ip`), remover `CF-Connecting-IP` (`header_up -CF-Connecting-IP`), que não é consumido nem por `web` nem por `api`.

### 2. Bypass do bloqueio de 2FA do administrador (e da limpeza de bloqueio no `ResetPassword`) por `IMemoryCache` compartilhado com `LoginAttempts` público (interação Task 2.0 × Task 3.0)

- **Locais:**
  - `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:35-36`, `:68-71`
  - `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:55`, `:65-66`
  - `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/MfaAttempts.cs:47`
- **Requisitos descumpridos:** RF-14 (`prd.md:166-183`), RN-19 (`prd.md:68-70`) e modelo de ameaça explícito do PRD (`prd.md:92-93`: impedir força bruta do 2FA por quem possui a senha do administrador).
- **Causa e evidência empírica:**
  - `LoginAttempts` (alimentado por tentativas públicas não autenticadas em `POST /api/v1/auth/login` com e-mails arbitrários inexistentes) e `MfaAttempts` (bloqueio de 2FA por conta `admin`) compartilham o mesmo `IMemoryCache` com `SizeLimit = 10_000` (`AttemptCacheKey = "accounts-attempts"`).
  - No `Microsoft.Extensions.Caching.Memory.MemoryCache` do .NET 10, quando `SizeLimit` é atingido, `cache.Set(...)` **descarta silenciosamente** novas entradas sem despejar entradas antigas e sem lançar exceção.
  - **Reproduzido empiricamente** no runtime .NET 10: após 10.000 entradas `SetSize(1)` com expiração de 15 min, `cache.Set("accounts-mfa:admin-1", ..., SetSize(1))` retorna silenciosamente com `cache.Get("accounts-mfa:admin-1") == null` (`BLOQ2_MFA_STORED_WHEN_FULL=False`).
  - **Impacto:** Um atacante com a senha do admin pode preencher as 10.000 entradas com falhas públicas em `/api/v1/auth/login` (~12 origens × 60 req/min em 15 min) e fazer `MfaAttempts.RecordFailure(accountId)` descartar silenciosamente todas as falhas — neutralizando o limite de 10 tentativas em múltiplos desafios. O mesmo descarte silencioso impede `LoginAttempts.Clear(normalizedEmail)` (`LoginAttempts.cs:65-66`) de gravar `ResetKey` quando o cache está cheio.
- **Correção esperada:**
  - Isolar `MfaAttempts` em um `IMemoryCache` keyed dedicado com seu próprio `SizeLimit` (só armazena IDs de contas `admin` autenticadas, nunca tráfego anônimo).
  - Garantir que `LoginAttempts.Clear(normalizedEmail)` não seja silenciosamente descartado quando o cache de falhas públicas atingir o limite (por exemplo, separando o cache/estrutura de marcadores de reset do cache de tentativas de login), com teste cobrindo a saturação do cache de login sem afetar `MfaAttempts` nem `Clear`.

---

## Classificação das recomendações das reviews 1.0–4.0 e novas recomendações (8 — não bloqueantes)

### Recomendações das reviews 1.0 a 4.0

1. **`1.0_task_review.md` (Rec #1 — documentar acoplamento de `X-Real-IP` no `Caddyfile` e `accounts-api.ts`):** **Resolvida** na tentativa 3 (`deploy/proxy/Caddyfile:52-57`). Não entra na contagem em aberto.
2. **`3.0_task_review.md` Rec #1 — `web/src/app/session-cookie.ts:47` (`data.length < tagEnd` vs `<= tagEnd`):** **Não bloqueante.** Payload de exatamente 28 bytes (ciphertext vazio) já é descartado sem 500 pelo `try/catch` em `:44-57`.
3. **`3.0_task_review.md` Rec #2 — `web/src/app/pending-mfa.ts:48-53` (`readPendingMfa()` retorna o objeto com `expiryTimer`):** **Não bloqueante.** Todos os chamadores (`entrar/segundo-fator/page.tsx:35` e `actions.ts:19`) consomem o objeto apenas no servidor sem serializá-lo; projetar `{ challengeToken, enrollmentRequired, expiresAt }` evita risco futuro em fronteira RSC/JSON.
4. **`3.0_task_review.md` Rec #3 — `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:112-117` (`admin.MapFallback("/{**path}", ...)` amplo sob `/admin/*`):** **Não bloqueante.** Hoje `/admin` só possui `/accounts`, exige `adminPolicy` e responde `404 ACCOUNTS_NOT_FOUND` em `application/problem+json` com `no-store`; restringir a `/admin/accounts` quando novos sub-recursos administrativos forem criados.

### Novas recomendações da revisão full (não bloqueantes)

5. **`docs/product/flow-state.json:115-119` (`NA20`):** ainda aponta para aprovação do PRD de endurecimento; atualizar na etapa de integração/encerramento (e limpar a duplicata pré-existente de `CAP-008` em `:65-71`).
6. **`web/src/app/google-login-action.ts:49-73` e `work/cap-001-cadastro-acesso/api-contract.yaml:385-420`:** `/auth/google-login` não declara `429` no contrato 1.0.1 (pré-existente para o limitador por IP, agora também emitido no bloqueio de 2FA admin em `GoogleLogin.cs:68-71`) e `googleProblem()` cai no erro genérico seguro em vez de mostrar o tempo de espera como `entrar/actions.ts:40-45`.
7. **`web/src/app/pending-mfa.ts:21`:** o `Map` em memória não tem teto absoluto de entradas (mitigado por TTL de 5 min, rate limit da API e exigência de credencial admin válida); um limite simples com evicção da entrada mais antiga reforçaria o RF-17.
8. **Operação / defesa em profundidade:** (a) na ativação da VPS (`docs/foundation/plataforma.md:79-85`), não publicar registro `AAAA` no Cloudflare sem IPv6 nativo no Docker Engine (evita SNAT pelo `userland-proxy` para gateway IPv4 fora de `trusted_proxies`); (b) restringir `Network__TrustedProxies` no `.env` da VPS às subnets exatas de `edge` e `internal` (conforme `deploy/.env.deploy.example:61`); (c) usar `crypto.timingSafeEqual` em `web/src/app/sessao/expirada/route.ts:12`.
9. **Unificação futura do e-mail em avisos de suspensão (fora do escopo de RF-19/DP-08):** `src/InflueConnect.Api/Authorization/AccountGate.cs:30`, `web/src/app/suspension-notice.tsx:1`, `web/src/app/anunciante/perfil/actions.ts:63` e `web/src/app/session-actions.ts:52` ainda citam `contato@influeconnect.com.br` (do PRD original); alinhar quando o domínio definitivo entrar em uso.
