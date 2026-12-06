# Revisão Full do PRD — CAP-001 Cadastro e acesso

Run: run.dYT17QY5

Modo: `full` · Tentativa: `2` · Branch: `feat/cap-001-cadastro-acesso`
- `base_ref`: `278e3c09d4f935df5d00756a5d9fc7f3810e3fb2`
- `target_ref`: `origin/main` (`99970772abffae2c81d8fd2f5149af5c623dc7db`)
- `validated_commit`: `ef0cf29e35c9261588d646cd7edf38a8ea6f6833`
- `validated_tree`: `9d06e132e006e5b4cd459a24df9296e05af8232e`
- Full anterior: tentativa `1` (`run.ls47lMYP`, `validated_commit` `519212d3bd4b249e712513e8b0acf4bb09951d69`, reprovada por B1 e B2).
- Estabilidade da árvore confirmada: `HEAD`, `HEAD^{tree}` e `git status --porcelain` (apenas `work/cap-001-cadastro-acesso/run-state.json` modificado pelo fluxo e este relatório `prd_review.md`) permaneceram idênticos do início ao fim da revisão; worktrees temporários do sensor foram removidos.

**Veredito — FULL VALIDATION APROVADA.** Toda a matriz reproduzível do CI no HEAD atual (`backend`, `web`, `contracts` e `docker`), a validação do `Caddyfile` com `caddy:2-alpine`, o sensor de discriminação (3 novas/reexecutadas nas fatias alteradas + 6 reaproveitadas da tentativa 1 = 0 sobreviventes) e a revisão de resolução de **B1** e **B2** passaram sem regressões. **0 bloqueantes** e **15 recomendações** não bloqueantes consolidadas.

---

## Matriz de verificação (CI — executada no HEAD `ef0cf29`)

Fonte: `.github/workflows/ci.yml` e `.github/workflows/deploy-production.yml` (sem workflows reutilizáveis). Como o diff desde `519212d` tocou `.github/workflows/ci.yml`, `deploy/docker-compose.deploy.yml`, `deploy/proxy/Caddyfile`, backend (`Accounts`), testes E2E e `web/`, a matriz completa reproduzível foi executada no HEAD atual.

| Componente | Job / Fonte | Passos obrigatórios e comandos executados | Limites / Regras | Exit | Resultado |
|---|---|---|---|---:|---|
| Backend (.NET 10) | `ci.yml#backend` | `dotnet tool restore` | `global.json` (.NET 10) | 0 | `dotnet-ef 10.0.12` restaurado |
| Backend (.NET 10) | `ci.yml#backend` | `dotnet restore InflueConnect.slnx` | Central package management | 0 | Restore concluído |
| Backend (.NET 10) | `ci.yml#backend` | `dotnet build InflueConnect.slnx --no-restore --configuration Debug` | `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `BannedSymbols.txt` | 0 | 0 warnings, 0 errors |
| Backend (.NET 10) | `ci.yml#backend` | `dotnet test InflueConnect.slnx --no-build --configuration Debug` | Sem limite de cobertura no CI; 0 falhas / 0 skipped | 0 | 253/253 passaram (Unit, Architecture, Integration, EndToEnd; 36,0 s) |
| Backend (.NET 10) | `ci.yml#backend` | `bash scripts/db/check-pending-migrations.sh` | 0 mudanças de modelo pendentes | 0 | Ok nos 9 `DbContext`s |
| Backend (.NET 10) | `ci.yml#backend` | `BASE_REF=origin/main bash scripts/ci/check-migrations-immutable.sh` (e confirmado também com `BASE_REF=278e3c09d4f935df5d00756a5d9fc7f3810e3fb2`) | Nenhuma migração existente alterada | 0 | Ok contra `origin/main` (`9997077`) e contra `278e3c09` |
| Web (Next.js) | `ci.yml#web` | `cd web && npm ci --ignore-scripts` | Lockfile íntegro, 0 vulnerabilidades | 0 | 426 pacotes, 0 vulnerabilidades |
| Web (Next.js) | `ci.yml#web` | `cd web && npm run lint` | `eslint .` sem erros | 0 | Sem erros/avisos |
| Web (Next.js) | `ci.yml#web` | `cd web && npm run typecheck` | `tsc --noEmit` sem erros | 0 | Sem erros |
| Web (Next.js) | `ci.yml#web` | `cd web && npm run build` | `next build` (sem runner de testes web no projeto; `tasks.md:89`) | 0 | 17 rotas compiladas |
| Contratos OpenAPI | `ci.yml#contracts` | `npx --yes @stoplight/spectral-cli lint 'work/**/api-contract.yaml' --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` | 0 erros (`--fail-severity=error`) | 0 | 0 erros, 1 aviso aceito (`tsg-collection-pagination-params` em municípios) |
| Docker / Compose | `ci.yml#docker` | `docker compose config --quiet` | Sintaxe/schema válidos | 0 | Ok |
| Docker / Compose | `ci.yml#docker` | `DEPLOY_ENV=homolog ... App__WebBaseUrl=... Auth__Jwt__SigningKey=... SESSION_SECRET=... Email__From=... docker compose -f deploy/docker-compose.deploy.yml --profile migrate config --quiet` e `APP_DOMAIN=example.invalid docker compose -f deploy/docker-compose.proxy.yml config --quiet` | Sintaxe/schema válidos com variáveis obrigatórias do CI | 0 | Ok |
| Docker / Compose | `ci.yml#docker` | `docker build` de `api`, `worker`, `web` e `migrator` (`influeconnect-*:ci`) | 4 imagens construídas sem erro (inclui 9 scripts SQL idempotentes no migrator) | 0 | 4/4 imagens construídas com sucesso |
| Proxy Caddy (adicional) | `deploy/proxy/Caddyfile` | `docker run --rm -e APP_DOMAIN=example.invalid -v "$PWD/deploy/proxy/Caddyfile:/etc/caddy/Caddyfile:ro" caddy:2-alpine caddy adapt --config /etc/caddy/Caddyfile --validate` | Sintaxe, `format filter` e `?Referrer-Policy` válidos | 0 | `adapt` gerou JSON válido com `?Referrer-Policy` condicional e filtro de `token`/`email`/`Referer`/`Cookie`/`Authorization` (único erro esperado no `--validate` foi ausência do cert montado na VPS) |

**Passos de CI não reproduzíveis localmente (classificados — esta execução não substitui publicação/deploy remoto):**
- `ci.yml#publish-images` (push em `main` + `vars.DEPLOY_ENABLED == 'true'` + credenciais GHCR).
- `ci.yml#deploy-homolog` e `deploy-production.yml#deploy-production` (push/dispatch + `DEPLOY_ENABLED == 'true'` + segredos SSH/VPS e ambientes GitHub).
- Qualidade externa: SonarCloud Quality Gate (check de PR, externo ao workspace).
- Contas externas (Resend, Google OAuth real, app autenticador físico) não existem neste ambiente; e-mail em arquivo e fakes cobrem o escopo automatizado conforme contexto da chamada.

---

## Confirmação de resolução dos bloqueantes da tentativa 1

### B1 — Jornada RF-05 (bloqueio por tentativas) → RF-06 (recuperação de senha) — **RESOLVIDO**

- **Commit:** `3f6bf99` (e revalidação da task 3.0 registrada em `work/cap-001-cadastro-acesso/3.0_task_review.md`).
- **Evidência conferida:**
  - `src/Modules/Accounts/InflueConnect.Accounts.Application/Interfaces/ILoginAttempts.cs:7` e `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:56-63` expõem `Clear(string normalizedEmail)` usando o mesmo lock e a mesma chave SHA-256 de `GetBlock`/`Complete`.
  - `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/ResetPassword/ResetPassword.cs:65-67` chama `loginAttempts.Clear(Account.NormalizeEmail(account.Email))` somente após `unitOfWork.CommitAsync` e `transaction.CommitAsync`; tentativas inválidas (token inválido ou senha fora da política) preservam o bloqueio.
  - `tests/InflueConnect.EndToEndTests/Accounts/PasswordResetTest.cs:219-242` (`ClearsTemporaryLoginBlockAfterSuccessfulPasswordReset`) prova a jornada completa (5× `401` → `429` com `Retry-After` de 15 min → redefinição inválida mantém `429` → redefinição válida `204` → login imediato `200` com a nova senha).
  - `web/src/app/entrar/actions.ts:40-45` e `web/src/app/entrar/login-form.tsx:22-32` exibem no alerta focado de `429` o tempo de espera e o link direto `<Link href="/esqueci-senha">recupere sua senha</Link>`, atendendo RF-05 (`prd.md:278-281`) e RF-06 (`prd.md:307-310`).

### B2 — Integração da CAP-001 com a plataforma de deploy e Caddy — **RESOLVIDO**

- **Commits na `main`:** `b73649c` e `59de914` (PR #9 `chore/plataforma-ajustes`), já na base da branch (`origin/main` `9997077`).
- **Evidência conferida:**
  - `deploy/docker-compose.deploy.yml:75-80` (`api`): mapeia `App__WebBaseUrl` (`:?`), `Auth__Jwt__SigningKey` (`:?`), `Auth__Jwt__Issuer` (`:-InflueConnect`), `Auth__Jwt__Audience` (`:-InflueConnect.Clients`) e `Google__ClientIds` (`:-`), e remove as chaves obsoletas `Email__*` e `Authentication__Google__*`.
  - `deploy/docker-compose.deploy.yml:116-120` (`worker`): mapeia `App__WebBaseUrl` (`:?`), `Email__Mode` (`:-resend`), `Email__From` (`:?`) e `Email__ResendApiKey: ${RESEND_API_KEY:-}`, compatível com `EmailOptions` e `AccountsEmailExtensions.cs:22-37`.
  - `deploy/docker-compose.deploy.yml:147-149` (`web`): mapeia `SESSION_SECRET` (`:?`) e `NEXT_PUBLIC_GOOGLE_CLIENT_ID` (`:-`), lidos em runtime do servidor por `web/src/app/session-cookie.ts:24` e `web/src/app/google-config.ts:1-5`.
  - `deploy/.env.deploy.example:31-60` e `.github/workflows/ci.yml:119-122`: alinhados com todas as chaves obrigatórias e opcionais da CAP-001.
  - `deploy/proxy/Caddyfile:21,26-40`: `?Referrer-Policy "strict-origin-when-cross-origin"` adaptado pelo `caddy:2-alpine` como header condicional (`require.headers.Referrer-Policy: null`), preservando `Referrer-Policy: no-referrer` nas rotas com token (`/confirmar-email`, `/redefinir-senha`, `/entrar/segundo-fator`); `structured_log` remove `token` e `email` da query e os headers `Referer`, `Cookie` e `Authorization`. Conferido em `api-contract.yaml` e `web/src` que não há outros parâmetros sensíveis em query string.

---

## Sensor de discriminação

Mutações reexecutadas no HEAD `ef0cf29` em worktree isolado `/tmp/cap-001-sensor-dYT17QY5` para todas as fatias cujos arquivos mudaram desde `519212d` (`V-02` e `V-03`, incluindo a correção de B1); fatias inalteradas reaproveitadas da tentativa 1 (`run.ls47lMYP`, commit `519212d`). Todas as mutações executadas compilaram com 0 warnings / 0 errors.

| Fatia | Origem | Arquivo e linha mutados | Mutação comportamental (critério de aceite) | Suíte focalizada | Resultado | Teste(s) que detectaram |
|---|---|---|---|---|---|---|
| V-01 (1.0) | Reaproveitada (`run.ls47lMYP`, `519212d`) | `RegisterAccount.cs:26` | Desabilita guarda `input.IsAdult != true` (RN-02 / RF-01) | `EndToEnd=Accounts - Register` (27 testes) | **MORTA** (exit 2, 1 falha) | `RequiresAdultDeclaration` |
| V-02 (2.0) | **Executada (`ef0cf29`)** | `LoginAttempts.cs:46` | Altera limite `FailureLimit` para `FailureLimit + 100` desabilitando o bloqueio por tentativas (RF-05) | `EndToEnd=Accounts - Session` (17 testes) | **MORTA** (exit 2, 2 falhas) | `BlocksOnTheSixthFailureForFifteenMinutes(exists: False)`, `BlocksOnTheSixthFailureForFifteenMinutes(exists: True)` |
| V-03a (3.0 / B1) | **Executada (`ef0cf29`)** | `ResetPassword.cs:67` | Troca `loginAttempts.Clear(Account.NormalizeEmail(account.Email))` por `loginAttempts.Clear(string.Empty)` (RF-05 → RF-06) | `EndToEnd=Accounts - PasswordReset` (10 testes) | **MORTA** (exit 2, 1 falha) | `ClearsTemporaryLoginBlockAfterSuccessfulPasswordReset` |
| V-03b (3.0) | **Executada (`ef0cf29`)** | `ResetPassword.cs:60` | Troca `refreshTokens.RevokeAccountAsync(account.Id, ...)` por `Guid.Empty` (RF-06) | `EndToEnd=Accounts - PasswordReset` (10 testes) | **MORTA** (exit 2, 1 falha) | `ChangesPasswordAndRevokesAllPreviouslyIssuedRefreshFamilies` |
| V-04 (4.0) | Reaproveitada (`run.ls47lMYP`, `519212d`) | `SaveAdvertiserProfile.cs:28` | Desabilita guarda `current.Role != "advertiser"` (RF-04 / RN-01) | `EndToEnd=Accounts - AdvertiserProfile` (10 testes) | **MORTA** (exit 2, 1 falha) | `OnlyAnAuthenticatedAdvertiserCanSaveAProfile` |
| V-05 (5.0) | Reaproveitada (`run.ls47lMYP`, `519212d`) | `GoogleLogin.cs:69` | Remove `account.ConfirmEmail()` ao ligar conta de senha (RF-03 / RN-06) | `EndToEnd=Accounts - Google` (7 testes) | **MORTA** (exit 2, 1 falha) | `LinksPasswordAccountByNormalizedEmailAndConfirmsItOnce` |
| V-06 (6.0) | Reaproveitada (`run.ls47lMYP`, `519212d`) | `AcceptTerms.cs:35` | Desabilita guarda de versão vigente `input.Request.Version != current.Version` (RN-03 / RF-07) | `EndToEnd=Accounts - Terms` (6 testes) | **MORTA** (exit 2, 1 falha) | `RejectsAPreviousVersionAndKeepsTheAccountBlocked` |
| V-07 (7.0) | Reaproveitada (`run.ls47lMYP`, `519212d`) | `VerifyMfa.cs:57` | Remove `challenge.Consume(now)` permitindo reuso do desafio (RF-08) | `EndToEnd=Accounts - AdminMfa` (11 testes) | **MORTA** (exit 2, 1 falha) | `EnrollsAndIssuesAnAdminSessionOnlyOnceUnderConcurrentVerification` |
| V-08 (8.0) | Reaproveitada (`run.ls47lMYP`, `519212d`) | `SuspendAccount.cs:29` | Remove `tokens.RevokeAccountAsync(...)` na suspensão (RN-10 / RF-09) | `EndToEnd=Accounts - AdminAccounts` (11 testes) | **MORTA** (exit 2, 2 falhas) | `SuspendsImmediatelyRevokesEveryRefreshTokenAndQueuesTheNotice`, `ReactivatesWithANewSessionAndReturnsTheHistoryNewestFirst` |

**Resultado do sensor:** 9/9 mutantes detectados (3 executados no HEAD + 6 reaproveitados de `run.ls47lMYP`), **0 sobreviventes**.

---

## Bloqueantes (0)

Nenhum.

---

## Recomendações consolidadas (não bloqueantes — 15)

Mantidas as 14 recomendações da tentativa 1 (`run.ls47lMYP`) e acrescida 1 observação de documentação/plataforma identificada no diff da PR #9:

1. **Propagação de IP real (`UseForwardedHeaders`) atrás do Caddy e BFF Next.js** (`PipelineExtensions.cs`, `RateLimitingExtensions.cs:19-22`, `web/src/app/accounts-api.ts`): pendência já registrada em `docs/foundation/plataforma.md:523-524`; endereçar antes de abrir para usuários reais.
2. **Limpeza de cookie em `401` no `proxy.ts` e nas Server Actions** (`web/src/proxy.ts:25-36`, `anunciante/perfil/actions.ts:40`, `admin/contas/[id]/actions.ts:39`).
3. **Resiliência/timeout no cliente HTTP do Resend** (`AccountsEmailExtensions.cs:35`): encadear `.AddStandardResilienceHandler(...)` como em `AccountsGoogleExtensions.cs:27-34`.
4. **Mover `ResultExtensions` para infraestrutura compartilhada da API e derivar nomes de campo dinamicamente em `GlobalExceptionHandler.CreateBodyProblem`** (`Accounts.Api/ApiModels/Responses/ResultExtensions.cs`, `GlobalExceptionHandler.cs:122-133`).
5. **Padronizar `OverridePropertyName` camelCase em `SaveAdvertiserProfileRequestValidator`** (`SaveAdvertiserProfileRequestValidator.cs:8-14`).
6. **Rotacionar `Account.SessionVersion` em `ResetPassword` e invalidar `MfaChallenge`s em `SuspendAccount`** (`ResetPassword.cs:60-65`, `SuspendAccount.cs:28-30`).
7. **Contador de falhas de MFA por conta admin entre desafios** (`LoginIssuer.cs:20-29`, `VerifyMfa.cs:43-50`).
8. **Verificar suspensão antes de ligar Google / confirmar e-mail** (`GoogleLogin.cs:63-77`).
9. **Posicionar `UseRateLimiter()` antes de `AccountGate`** (`PipelineExtensions.cs:15-16`).
10. **Cobertura de testes de regressão direcionados:** unitários para `SensitiveQuery`/`SensitiveQueryProcessor` e `Account` (`Suspend`/`Reactivate`/`AcceptTerms`); teste automatizado do CLI `provision-admin` no host Worker, asserção de `EmailConfirmationRequested` em `WorkerHostStartupTest`, teste negativo de `Auth:Jwt:SigningKey` no `ValidateOnStart` da API e cenários `400`/`403` complementares nos E2E.
11. **Privacidade e observabilidade complementares:** ignorar `/admin/contas` em `web/next.config.ts:8` (`logging.incomingRequests.ignore`) e opcionalmente incluir `no-referrer` nessa rota; remover `Authorization`/`Cookie`/`Referer` case-insensitively no `ScrubRequest` do Sentry (`ObservabilityExtensions.cs:172-174`); reutilizar `InflueConnectTelemetry.Meter` com `unit` em `AccountsTelemetry.cs:8-12`; adicionar `wrap json` explícito no `format filter` de `deploy/proxy/Caddyfile:30`; publicar o canal LGPD `contato@influeconnect.com.br` nos termos/rodapé antes de produção.
12. **Endurecimento de sessão/memória na web e API:** checar `data.length > ivLength + tagLength` e `{ authTagLength: tagLength }` em `web/src/app/session-cookie.ts:45-50`, limitar tamanho de `IMemoryCache` (`AccountsModuleExtensions.cs:62`) e remover entrada anterior em `web/src/app/pending-mfa.ts:29-34`.
13. **Consistência de 404 em `/admin/accounts/{accountId}` não-GUID** (`AccountsModuleExtensions.cs:102`): `MapFallback` devolve 404 vazio em vez de `application/problem+json` com `ACCOUNTS_NOT_FOUND`.
14. **Polimento de UX na web:** usar `form.has("acceptedTermsVersion")` em `web/src/app/google-login-action.ts:17`, adicionar link direto para `/entrar` no estado `202` de `registration-form.tsx:21-28` e aproximar `<SignOutForm />` da ação em `/termos/aceitar`.
15. **Atualizar tabela §3.4 e referências de `docs/foundation/plataforma.md`** (`plataforma.md:216,241-247,381,538`): a tabela §3.4 ainda lista `RESEND_FROM_EMAIL`, `GOOGLE_CLIENT_ID` e `GOOGLE_CLIENT_SECRET` (substituídos por `Email__Mode`, `Email__From`, `Google__ClientIds`, `NEXT_PUBLIC_GOOGLE_CLIENT_ID`, `App__WebBaseUrl`, `Auth__Jwt__*` e `SESSION_SECRET` no `deploy/docker-compose.deploy.yml`, em `deploy/.env.deploy.example` e na §7.5), e as linhas `216`/`381` ainda mencionam `*.homolog.${APP_DOMAIN}` (substituído por `api-homolog.${APP_DOMAIN}` na `adr-004.md`).

---

## Resumo de contagem

- **Bloqueantes:** 0
- **Recomendações:** 15
- **Sensor de discriminação:** 9/9 mortas (3 executadas em `ef0cf29` + 6 reaproveitadas de `run.ls47lMYP`/`519212d`), 0 sobreviventes
- **Veredito:** `FULL VALIDATION APROVADA` (`outcome: approved`, `gate: passed`)
