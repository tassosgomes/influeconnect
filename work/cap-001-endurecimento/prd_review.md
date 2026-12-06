# Revisão Full do PRD — CAP-001 Cadastro e acesso: endurecimento

Run: run.568Vxgah

- **Modo:** full (tentativa 2)
- **Branch:** `feat/cap-001-endurecimento`
- **base_ref:** `481dcf5b8612a4b3ca776dc05871b8501c89396c` (`origin/main`)
- **target_ref:** `origin/main` (`481dcf5b8612a4b3ca776dc05871b8501c89396c`)
- **validated_commit:** `6fb83b13b773b71880563d5d3d4f6ce1adb94078`
- **validated_tree:** `7ab924971b7e5ff412d2f346c501e17b8d1b50ff`
- **Estabilidade da árvore:** `HEAD`, árvore e `git status --porcelain` (`M work/cap-001-endurecimento/run-state.json`) permaneceram idênticos antes e depois da matriz do CI, da revisão semântica e do sensor em worktrees isolados (removidos ao final).
- **Bloqueantes da tentativa 1 (`run.DdSMTbHa`):** ambos **resolvidos e verificados** (`81e483d` e `2c4e46f`).
- **Bloqueantes abertos:** 2 (1 regressão funcional da task 3.0 em `web/src/proxy.ts` + 1 mutante sobrevivente no sensor de discriminação em `LoginAttempts.cs:48`)
- **Recomendações:** 11 (não bloqueantes)
- **Veredito:** FULL VALIDATION REPROVADA

---

## Matriz de evidência por componente (CI + Proxy)

Fonte principal: `.github/workflows/ci.yml` (sem workflows reutilizáveis externos; `.github/workflows/deploy-production.yml` é apenas `workflow_dispatch`). Como a base avançou para `481dcf5b8612a4b3ca776dc05871b8501c89396c` (PR #12: `DESIGN.md` e `.impeccable/design.json`), a matriz completa foi reexecutada sobre `6fb83b13b773b71880563d5d3d4f6ce1adb94078`.

| Componente | Fonte | Passos obrigatórios e limites | Comando executado | Exit | Resultado |
|---|---|---|---|---:|---|
| Backend (.NET 10) | `ci.yml` job `backend` | Restore tools/solution, build (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `BannedSymbols.txt`, `TsgCheckBannedPackages`) | `dotnet tool restore && dotnet restore InflueConnect.slnx && dotnet build InflueConnect.slnx --no-restore --configuration Debug` | 0 | 0 warnings, 0 errors |
| Backend (.NET 10) | `ci.yml` job `backend` | Suíte agregada (Unit, Architecture, Integration, EndToEnd) | `dotnet test InflueConnect.slnx --no-build --configuration Debug` | 0 | 272/272 passaram (0 falhas, 0 pulados) |
| Backend (.NET 10) | `ci.yml` job `backend` | Sem pendências de modelo nos 9 `DbContext`s | `bash scripts/db/check-pending-migrations.sh` | 0 | 9 DbContexts sem alterações pendentes |
| Backend (.NET 10) | `ci.yml` job `backend` (PR) | Migrations da base preservadas | `BASE_REF=481dcf5b8612a4b3ca776dc05871b8501c89396c bash scripts/ci/check-migrations-immutable.sh` | 0 | Nenhuma migration da base alterada |
| Web (Next.js) | `ci.yml` job `web` | `npm ci`, lint, typecheck, build de produção (sem runner de testes automatizados em `web/package.json`) | `cd web && npm ci --ignore-scripts && npm run lint && npm run typecheck && npm run build` | 0 | 426 pacotes, ESLint 0 erros, `tsc` 0 erros, Next.js 16.5.0 build OK (18 rotas) |
| Contrato OpenAPI | `ci.yml` job `contracts` | Spectral `--fail-severity=error` sobre `work/**/api-contract.yaml` (contrato 1.0.1 congelado em `contracts.md`) | `npx --yes @stoplight/spectral-cli lint 'work/**/api-contract.yaml' --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` | 0 | 0 erros, 1 warning pré-existente (`regions/.../municipalities`) |
| Docker & Compose | `ci.yml` job `docker` | Validação dos 3 Compose (local, deploy `--profile migrate`, proxy) + build das 4 imagens | `docker compose config --quiet`; `deploy/docker-compose.deploy.yml --profile migrate config --quiet`; `deploy/docker-compose.proxy.yml config --quiet`; `docker build` de `api`, `worker`, `web`, `migrator` | 0 | 3 Compose válidos; 4 imagens construídas sem erros |
| Proxy (Caddy 2) | `docs/foundation/plataforma.md` / `1_task.md` | Validação sintática e estrutural de `deploy/proxy/Caddyfile` com certificado TLS descartável (`origin.pem`/`origin.key`) | `docker run --rm -e APP_DOMAIN=example.invalid ... caddy:2-alpine caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile` | 0 | `Valid configuration` |
| Qualidade diff | — | Espaços em branco/conflitos | `git diff --check 481dcf5b8612a4b3ca776dc05871b8501c89396c..HEAD` | 0 | Limpo |

**Passos não reproduzíveis localmente (fora do espelho completo do CI):**
- `publish-images` (`ci.yml:162-229`): exige evento `push` na `main`, variável `DEPLOY_ENABLED == 'true'` e credenciais GHCR.
- `deploy-homolog` (`ci.yml:231-258`) e `deploy-production.yml`: exigem ambientes `homolog`/`prod`, segredos SSH da VPS e imagem publicada no GHCR.
- SonarCloud Quality Gate (`tasks.md:56`): serviço externo, não executável localmente.
- Contas externas (Resend, Google OAuth, Sentry real): verificadas com fakes/adaptadores controlados conforme contexto da chamada (não é bloqueio).

---

## Verificação das correções da tentativa 1 (`run.DdSMTbHa`) e `DESIGN.md`

- **Bloqueante 1 anterior (`2c4e46f`, task 4.0 — IP real no Sentry + `CF-Connecting-IP` no Caddy): RESOLVIDO.**
  - `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:25-38, 150-191` passou a remover de forma case-insensitive `Authorization`, `Cookie`, `Referer`, `X-Forwarded-For`, `X-Real-IP`, `CF-Connecting-IP`, `CF-Connecting-IPv6`, `True-Client-IP`, `X-Client-IP`, `Forwarded` e `X-Original-For` em eventos (`SetBeforeSend`) e transações (`SetBeforeSendTransaction`).
  - `deploy/proxy/Caddyfile:57` adicionou `header_up -CF-Connecting-IP` no snippet `(upstream_client_ip)` usado pelos 4 proxies (`prod-web`, `prod-api`, `homolog-web`, `homolog-api`).
  - `tests/InflueConnect.IntegrationTests/Observability/SentryPrivacyTest.cs:23-227` reproduz o cenário real com `TestServer` + `UseForwardedHeaders()` (`192.0.2.0/24`, `ForwardLimit = 1`) e confirma ausência de cabeçalhos e valores brutos de IP/segredos em eventos e transações (4/4 passaram; mutantes M9 e M10 mortos).
- **Bloqueante 2 anterior (`81e483d`, task 2.0 — `IMemoryCache` compartilhado): RESOLVIDO.**
  - `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:35-40, 72-79` isolou três `IMemoryCache` keyed com `SizeLimit` próprios (`accounts-login-attempts` = 10.000, `accounts-login-resets` = 10.000, `accounts-mfa-attempts` = 1.000), descartados pelo container DI no shutdown.
  - `LoginAttempts` (`:11-12, 66, 78-82`) grava marcadores de reset em `accounts-login-resets`; `MfaAttempts` (`:9`) usa apenas `accounts-mfa-attempts`, acessível somente a administradores ativos com desafio válido (`VerifyMfa.cs:25-51`).
  - `tests/InflueConnect.EndToEndTests/Accounts/HardeningAttemptCacheIsolationTest.cs:38-105` confirma isolamento sob saturação (2/2 passaram; mutantes M3 e M4 mortos).
- **Conformidade com `DESIGN.md` e `.impeccable/design.json` (PR #12, `481dcf5`):**
  - O rodapé (`web/src/app/layout.tsx:28-36`, `web/src/app/globals.css:56-88`) e a seção de privacidade nos termos (`web/src/app/termos/terms-documents.tsx:5-35`) respeitam as regras nomeadas do `DESIGN.md`: `Urucum Toca` (`#b5360a` apenas nos links interativos), `Verde É Prova`, `Sombra Só Onde Flutua` (rodapé plano), `Algarismo Tabular`, `Rótulo Humano` (PT-BR direto), `Polegar Primeiro` (`.auth-link` com `min-height: 44px` e `margin-bottom` mobile para não ficar sob `.submit-bar`), modo Claro único e contraste AA/AAA (~7,1:1 e ~5,4:1 sobre `#fbf1e6`). Divergências herdadas de tokens em `globals.css` ficam em Recomendações.
- **Rastreabilidade de specs e contrato 1.0.1:** RF-10 a RF-19, RN-16 a RN-22, DP-07/DP-08, TD-H1 a TD-H4, ADR-003 e ADR-004 atendidos no código — exceto pela regressão de prefetch administrativo na task 3.0 e pela lacuna de cobertura pós-`Clear()` detectada pelo sensor (abaixo).

---

## Sensor de discriminação (10 mutações comportamentais em worktrees isolados)

Executado em `git worktree add --detach` temporários fora da árvore real (removidos ao final; `HEAD` e `git status` confirmados inalterados). Todas as falhas dos mutantes mortos foram conferidas nos logs como falhas reais de asserção (não de infraestrutura).

| ID | Fatia / Critério | Arquivo e linha | Mutação comportamental | Suíte focalizada | Exit | Resultado |
|---|---|---|---|---|---:|---|
| M1 | H-1 / RF-10 (fail-closed) | `src/InflueConnect.Api/Extensions/ForwardedHeadersExtensions.cs:26` | Habilita `ForwardedHeaders.XForwardedFor` mesmo com `cidrs` vazio | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** (1/3 falhou: `IgnoresForwardedOriginsWithoutATrustedProxy`) |
| M2 | H-1 / RF-11 (ordem pipeline) | `src/InflueConnect.Api/Extensions/PipelineExtensions.cs:16-17` | Inverte `UseRateLimiter()` para depois de `UseMiddleware<AccountGate>()` | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** (1/3 falhou: `RejectsAboveTheLimitBeforeLookingUpAnAuthenticatedAccount`) |
| M3 | H-2 / RF-14 (cache isolado 2FA) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/MfaAttempts.cs:9` | Troca `MfaAttemptCacheKey` para `LoginAttemptCacheKey` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** (1/8 falhou: `MfaAttemptsUsesItsOwnBoundedCacheIndependentOfLoginAttempts`) |
| M4 | H-2 / RF-12 (cache isolado `Clear`) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:12` | Troca `LoginResetCacheKey` para `LoginAttemptCacheKey` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** (1/8 falhou: `SaturatingPublicLoginCacheDoesNotBypassAdminMfaLockoutOrDropLoginClear`) |
| M5 | H-1+H-2 / RF-10 + RN-08 (re-bloqueio pós-`Clear`) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:48` | Troca `Reset = ResetOf(normalizedEmail)` por `Reset = 0` | Toda `InflueConnect.EndToEndTests` (112 testes) | 0 | **SOBREVIVENTE (bloqueante)** — 112/112 passaram |
| M6 | H-2 / RF-13 (suspensão invalida 2FA) | `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/SuspendAccount/SuspendAccount.cs:31` | Omite `await mfaChallenges.InvalidateAccountAsync(...)` (`_ = mfaChallenges;`) | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** (1/8 falhou: `SuspendingAdminConsumesPendingChallengeEvenAfterReactivation`) |
| M7 | H-3 / RF-16 (retry Resend) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsEmailExtensions.cs:46` | Desabilita predicado `AbsolutePath == "/emails"` no retry | `Integration=Accounts - Hardening Robustness` | 2 | **Morto** (2/2 falharam) |
| M8 | H-3 / RF-18 (404 admin) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:123` | Troca `ACCOUNTS_NOT_FOUND` para `ACCOUNTS_WRONG_CODE` | `EndToEnd=Accounts - Hardening Robustness` | 2 | **Morto** (1/1 falhou) |
| M9 | H-4 / RF-19 (Sentry IP `X-Real-IP`) | `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:31` | Remove `"X-Real-IP"` de `SensitiveRequestHeaders` | `Integration=Observability - Privacy` | 2 | **Morto** (4/4 falharam) |
| M10 | H-4 / RF-19 (Sentry transações) | `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:165` | Remove `ScrubRequest(transaction.Request)` em `SetBeforeSendTransaction` | `Integration=Observability - Privacy` | 2 | **Morto** (2/4 falharam) |

**Resultado do sensor:** 9/10 mortos, **1 sobrevivente (M5)**. Limitação declarada: o frontend Next.js não possui suíte automatizada de testes; a verificação da web apoia-se em revisão estática, lint/typecheck/build e nos cenários manuais registrados nas tasks 3.0 e 4.0.

---

## Bloqueantes (2)

### 1. Regressão na task 3.0: prefetch do Next.js em `/admin/*` apaga o cookie válido renovável do administrador quando o `accessToken` de 15 min expira

- **Locais:**
  - `web/src/proxy.ts:18-23, 34-38, 57-62`
  - `web/src/app/admin/contas/page.tsx:83-84, 101, 120, 123` e `web/src/app/admin/contas/[id]/page.tsx:28` (`<Link>` com prefetch padrão)
- **Requisitos / jornada descumpridos:** Regressão direta introduzida na task 3.0 (`a228c5b`) sobre RF-17 (`prd.md:215-230`) e a jornada de renovação transparente da sessão de 7 dias da CAP-001 (`work/cap-001-cadastro-acesso/prd.md`).
- **Causa e evidência:**
  - Antes da task 3.0 (`481dcf5`), `authorizeAdmin` em `401` respondia `NextResponse.redirect(new URL("/entrar", request.url), 303)` sem limpar o cookie. Em `a228c5b`, `web/src/proxy.ts:38` passou a retornar `toLogin(request)`, que envia `Set-Cookie: influeconnect_session=; Path=/; Max-Age=0` (`:60`).
  - Porém `web/src/proxy.ts:18-20` pula intencionalmente a renovação em requisições de prefetch (`const refresh = sessionNeedsRefresh(session) && !prefetch;`), mantendo `activeSession` com o `accessToken` expirado (enquanto o `refreshToken` de 7 dias segue válido), e na linha `:23` **ainda executa `authorizeAdmin(request, activeSession.accessToken)`**.
  - Assim, qualquer administrador que fique >15 min em `/admin/contas` (ou `/admin/contas/[id]`) e acione um prefetch de `<Link>` (`Next-Router-Prefetch: 1`) dispara `GET /accounts/me` com o JWT expirado → `401` → `toLogin(request)` com `Max-Age=0` → o navegador aplica o `Set-Cookie` da resposta de prefetch same-origin e **destrói a sessão válida antes mesmo do clique**, obrigando novo login + 2FA.
  - Nas rotas não administrativas, a própria task 3.0 evitou esse efeito em `web/src/app/sessao/expirada/route.ts:7-9` devolvendo `204` sem apagar o cookie quando `RSC: 1`.
- **Correção esperada:**
  - Em `web/src/proxy.ts`, nunca limpar o cookie durante `prefetch`: em rotas `/admin/*` com `prefetch === true`, quando `sessionNeedsRefresh(session)` for `true` (ou quando `authorizeAdmin` receber `401` em prefetch), devolver `new NextResponse(null, { status: 204, headers: { "Cache-Control": "private, no-store" } })` sem `Set-Cookie: Max-Age=0`, permitindo que a navegação real renove o token ou limpe a sessão.

### 2. Mutante sobrevivente no sensor de discriminação (M5): nenhuma suíte verifica o re-bloqueio de login após `LoginAttempts.Clear()`

- **Locais:**
  - Código mutado: `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:48` (interação com `:66, 78-82`, introduzida em `2df2090`/`81e483d`)
  - Testes que deveriam ter falhado: `tests/InflueConnect.EndToEndTests/Accounts/HardeningOriginLockoutTest.cs:39-54` e/ou `tests/InflueConnect.EndToEndTests/Accounts/HardeningAttemptCacheIsolationTest.cs:62-65`
- **Critério de aceite correspondente:** RF-10 (`prd.md:98-118`, bloqueio por tentativas por conta + origem), RN-08 (`work/cap-001-cadastro-acesso/prd.md`) e regra do sensor de discriminação (`roles/validator.md`).
- **Mutação aplicada:** `new AttemptWindow { Reset = ResetOf(normalizedEmail) }` → `new AttemptWindow { Reset = 0 }` em `LoginAttempts.cs:48`.
- **Impacto comportamental não discriminado:** Após qualquer redefinição de senha (`Clear(email)` grava `ResetOf(email) >= 1` no cache `accounts-login-resets` por 15 min), cada nova falha cria uma janela com `Reset = 0`; na falha seguinte, `Current()` avalia `attempts.Reset < ResetOf(email)` (`:78`) e remove a entrada (`:80`), desativando por completo o bloqueio de 5 tentativas durante 15 minutos após toda redefinição de senha.
- **Evidência:** Com a mutação ativa, todos os **112/112** testes de `InflueConnect.EndToEndTests` passaram (`exit 0`).
- **Correção esperada (somente teste — o código de produção em `LoginAttempts.cs:48` está correto):**
  - Adicionar asserção em `HardeningOriginLockoutTest` (ou `HardeningAttemptCacheIsolationTest`) executando 5 novas falhas da mesma origem após `Clear(email)` / redefinição de senha e confirmando que a 6ª tentativa volta a responder `429 ACCOUNTS_TOO_MANY_ATTEMPTS` com `Retry-After`.

---

## Recomendações (11 — não bloqueantes)

### Segurança, privacidade e testes (novas / defesa em profundidade)

1. **Paridade de cabeçalhos de IP no Caddy e Sentry (`deploy/proxy/Caddyfile:35-48, 54-58` e `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:25-38`):** No Caddy `(structured_log)` e `(upstream_client_ip)`, remover também `Cf-Connecting-Ipv6`, `Cf-Pseudo-Ipv4`, `True-Client-Ip`, `Forwarded`, `X-Client-Ip` e `X-Original-For` (hoje só `CF-Connecting-IP`/`X-Forwarded-For`/`X-Real-IP` são removidos nos logs e só `-CF-Connecting-IP` no upstream); no Sentry, incluir `CF-Pseudo-IPv4` ou migrar `ScrubRequest` para allowlist de cabeçalhos + limpar `request.Env`/`request.Other` e registrar `SetBeforeBreadcrumb`.
2. **Dívida pré-existente em `SensitiveQuery.cs:14-16` (fora do diff desta entrega):** `QueryHelpers.ParseQuery(query)` usa comparação case-sensitive, então `?Email=...` ou `?Token=...` em chamadas diretas à API (onde o binding de `AdminAccountQuery` é case-insensitive) escapam da filtragem no Sentry e no OTel; usar `StringComparison.OrdinalIgnoreCase` em `SensitiveQuery.cs` (e alinhar o `Caddyfile:36-39`).
3. **`SentryPrivacyTest.cs:125-132` (transação HTTP automática):** `HttpRequestTransactionOmitsOriginAndSensitiveHeaders` inicia uma transação manual no handler e `RecordingSentryTransport` resolve no primeiro item de transação, antes da transação automática do middleware `SentryTracingMiddleware`; testar também a transação gerada automaticamente pelo middleware.
4. **Determinismo de saturação em `HardeningAttemptCacheIsolationTest.cs:53-75`:** Em M3, o 1º teste passou porque a compactação assíncrona de 5% do `MemoryCache` liberou slots entre `SaturateLoginCache` e as chamadas HTTP de MFA (M3 foi morto pelo 2º teste). Reafirmar a saturação antes das falhas de MFA (ou isolar o teste unitário do cache) fortalece o 1º teste.
5. **Descarte de `WebApplicationFactory` intermediária e helpers duplicados:** Em `HardeningAttemptCacheIsolationTest.cs:107-109` e `HardeningOriginLockoutTest.cs:56-58`, `fixture.WithRateLimit(1000).WithWebHostBuilder(...)` deixa a factory intermediária para o teardown da fixture; `Totp`/`WrongCode` podem ser compartilhados entre `AdminMfaTest.cs:255-285` e `HardeningAttemptCacheIsolationTest.cs:211-242`.

### Conformidade incremental com `DESIGN.md` (PR #12 — dívida pré-existente em `web/src/app/globals.css`)

6. **Tokens e detalhes visuais em `web/src/app/globals.css` e `terms-documents.tsx`:** Alinhar `--border` de `#eadccd` (`damasco-300`) para `#e9ded3` (`tinta-200`, `border/default`), migrar nomes de variáveis para `--color-*` / `--space-*`, adotar o anel duplo `:focus-visible` (`urucum-500`) e avaliar a altura de linha de `<a className="text-action auth-link">` inline dentro do parágrafo em `web/src/app/termos/terms-documents.tsx:29-32`.

### Remanescentes da tentativa 1 (ainda não bloqueantes; `flow-state.json` `NA20` e `CAP-008` duplicada foram resolvidos em `073b2e7`)

7. **`web/src/app/session-cookie.ts:47` (`data.length < tagEnd` vs `<= tagEnd`):** Payload de exatamente 28 bytes já é descartado sem 500 pelo `try/catch` em `:44-57`.
8. **`web/src/app/pending-mfa.ts:21, 48-53`:** Projetar `{ challengeToken, enrollmentRequired, expiresAt }` sem expor `expiryTimer` em `readPendingMfa()`, e considerar teto absoluto de entradas com evicção da mais antiga no `Map`.
9. **`src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:118-125`:** Restringir `admin.MapFallback("/{**path}", ...)` a `/admin/accounts` quando novos sub-recursos administrativos forem criados.
10. **`web/src/app/google-login-action.ts:49-73` e `work/cap-001-cadastro-acesso/api-contract.yaml` (1.0.1):** Documentar `429` em `/auth/google-login`, `/auth/refresh` e `/accounts/email-confirmations` na próxima revisão do contrato e exibir `Retry-After` em `googleProblem()` como em `entrar/actions.ts:40-45`.
11. **Operação / defesa em profundidade:** (a) não publicar registro `AAAA` no Cloudflare sem IPv6 nativo no Docker Engine (`docs/foundation/plataforma.md:79-85`); (b) restringir `Network__TrustedProxies` no `.env` da VPS às subnets exatas de `edge` e `internal` (`deploy/.env.deploy.example:61`); (c) usar `crypto.timingSafeEqual` em `web/src/app/sessao/expirada/route.ts:12` e incluir `sessao/expirada` em `web/next.config.ts:8`; (d) unificar `contato@influeconnect.com.br` nos avisos de suspensão (`AccountGate.cs:30`, `suspension-notice.tsx:1`, `anunciante/perfil/actions.ts:63`, `session-actions.ts:52`) quando o domínio definitivo entrar em uso; (e) atualizar `"updated"` em `docs/product/flow-state.json:4`.
