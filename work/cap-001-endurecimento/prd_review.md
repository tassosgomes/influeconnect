# Revisão Full do PRD — CAP-001 Cadastro e acesso: endurecimento

Run: run.npSabfUF

- **Modo:** full (tentativa 3)
- **Branch:** `feat/cap-001-endurecimento`
- **base_ref:** `481dcf5b8612a4b3ca776dc05871b8501c89396c` (`origin/main`)
- **target_ref:** `origin/main` (`481dcf5b8612a4b3ca776dc05871b8501c89396c`)
- **validated_commit:** `ae0a9e40440b0656b08de1e5515cefad03e50740`
- **validated_tree:** `ad36c94bd96db676bb717f0f06274a21a4820282`
- **Estabilidade da árvore:** `HEAD`, árvore (`ad36c94bd96db676bb717f0f06274a21a4820282`) e `git status --porcelain` (` M work/cap-001-endurecimento/run-state.json`) permaneceram idênticos antes e depois de todos os checks do CI, da verificação ao vivo do proxy standalone e do sensor de discriminação em worktree temporário isolado (removido ao final).
- **Bloqueantes da tentativa 2 (`run.568Vxgah`, sobre `6fb83b13b773b71880563d5d3d4f6ce1adb94078`):** ambos **resolvidos e verificados** (`0cd3743` e `ae0a9e4`).
- **Bloqueantes abertos:** 0
- **Recomendações:** 11 (não bloqueantes)
- **Veredito:** FULL VALIDATION APROVADA

---

## Escopo alterado desde a tentativa 2 (`6fb83b13b773b71880563d5d3d4f6ce1adb94078..HEAD`)

A base `origin/main` (`481dcf5b8612a4b3ca776dc05871b8501c89396c`) não avançou desde a tentativa 2 e nenhum arquivo compartilhado de build/CI (`Directory.Build.*`, `Directory.Packages.props`, `global.json`, `nuget.config`, `contracts/`, compose, `.github/`) foi alterado. Os únicos arquivos de código/teste alterados foram:

- `tests/InflueConnect.EndToEndTests/Accounts/HardeningAttemptCacheIsolationTest.cs` (componente Backend)
- `web/next.config.ts`, `web/src/proxy.ts`, `web/src/app/sessao/prefetch/route.ts` (componentes Web e imagem Docker `web`)

Conforme `roles/validator.md` ("Full a partir da segunda tentativa"), Backend, Web e a imagem Docker `web` foram reexecutados integralmente sobre `ae0a9e40440b0656b08de1e5515cefad03e50740`; Contrato OpenAPI, Compose + imagens `api`/`worker`/`migrator` e Caddy tiveram evidência **reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`).

---

## Matriz de evidência por componente (CI + Proxy + Runtime Web)

Fonte principal: `.github/workflows/ci.yml` (sem workflows reutilizáveis externos; `.github/workflows/deploy-production.yml` é apenas `workflow_dispatch`).

| Componente | Fonte | Passos obrigatórios e limites | Comando executado | Exit | Resultado |
|---|---|---|---|---:|---|
| Backend (.NET 10) | `ci.yml` job `backend` | Restore tools/solution, build (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `BannedSymbols.txt`, `TsgCheckBannedPackages`) | `dotnet tool restore && dotnet restore InflueConnect.slnx && dotnet build InflueConnect.slnx --no-restore --configuration Debug` | 0 | 0 warnings, 0 errors |
| Backend (.NET 10) | `ci.yml` job `backend` | Suíte agregada (Unit, Architecture, Integration, EndToEnd) | `dotnet test InflueConnect.slnx --no-build --configuration Debug` | 0 | 273/273 passaram (0 falhas, 0 pulados) |
| Backend (.NET 10) | `ci.yml` job `backend` | Sem pendências de modelo nos 9 `DbContext`s | `bash scripts/db/check-pending-migrations.sh` | 0 | 9 DbContexts sem alterações pendentes |
| Backend (.NET 10) | `ci.yml` job `backend` (PR) | Migrations da base preservadas | `BASE_REF=481dcf5b8612a4b3ca776dc05871b8501c89396c bash scripts/ci/check-migrations-immutable.sh` | 0 | Nenhuma migration da base alterada |
| Web (Next.js) | `ci.yml` job `web` | `npm ci --ignore-scripts` | `cd web && npm ci --ignore-scripts` | 0 | 426 pacotes, 0 vulnerabilidades |
| Web (Next.js) | `ci.yml` job `web` | Lint | `cd web && npm run lint` | 0 | ESLint 0 erros |
| Web (Next.js) | `ci.yml` job `web` | Typecheck | `cd web && npm run typecheck` | 0 | `tsc --noEmit` 0 erros |
| Web (Next.js) | `ci.yml` job `web` | Build de produção (sem runner de testes automatizados em `web/package.json`) | `cd web && npm run build` | 0 | Next.js 16.5.0 build OK (19 rotas + Proxy) |
| Web (runtime standalone) | Evidência adicional do proxy (`RF-17`) | Matriz prefetch/navegação × estado de sessão × admin/não admin + cabeçalhos `next.config.ts` sob `HOSTNAME=0.0.0.0` e cabeçalhos de proxy | `node .../scratch/verify-proxy-matrix.mjs` contra `web/.next/standalone/server.js` | 0 | 96 cenários de prefetch (`204`, sem `Set-Cookie`, 0 chamadas à API) + navegação doc/RSC válida, expirada renovável e inválida/401 + cabeçalhos: todos passaram |
| Docker (imagem `web`) | `ci.yml` job `docker` | Build da imagem `web` (`web/Dockerfile`, contexto `./web`) | `docker build -f web/Dockerfile -t influeconnect-web:ci ./web` | 0 | Imagem `influeconnect-web:ci` construída sem erros |
| Docker & Compose (`api`, `worker`, `migrator`, Compose) | `ci.yml` job `docker` | Validação dos 3 Compose + build de `api`, `worker`, `migrator` | **Reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`) | 0 | 3 Compose válidos; 3 imagens construídas sem erros |
| Contrato OpenAPI | `ci.yml` job `contracts` | Spectral `--fail-severity=error` sobre `work/**/api-contract.yaml` | **Reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`) | 0 | 0 erros, 1 warning pré-existente (`regions/.../municipalities`) |
| Proxy (Caddy 2) | `docs/foundation/plataforma.md` / `1_task.md` | Validação sintática e estrutural de `deploy/proxy/Caddyfile` | **Reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`) | 0 | `Valid configuration` |
| Qualidade diff | — | Espaços em branco/conflitos | `git diff --check 481dcf5b8612a4b3ca776dc05871b8501c89396c..HEAD` | 0 | Limpo |

**Passos não reproduzíveis localmente (fora do espelho completo do CI):**
- `publish-images` (`ci.yml:162-229`): exige evento `push` na `main`, variável `DEPLOY_ENABLED == 'true'` e credenciais GHCR.
- `deploy-homolog` (`ci.yml:231-258`) e `deploy-production.yml`: exigem ambientes `homolog`/`prod`, segredos SSH da VPS e imagem publicada no GHCR.
- SonarCloud Quality Gate (`tasks.md:56`): serviço externo, não executável localmente.
- Contas externas (Resend, Google OAuth, Sentry real): verificadas com fakes/adaptadores controlados conforme contexto da chamada (não é bloqueio).

---

## Verificação das correções da tentativa 2 (`run.568Vxgah`)

### Bloqueante 1 (`0cd3743`, task 3.0 — proxy / prefetch em rotas protegidas): RESOLVIDO

- **Implementação revisada:**
  - `web/src/proxy.ts:86-125`: `config.matcher` exclui requisições com qualquer um dos 4 cabeçalhos de prefetch (`next-router-prefetch`, `next-router-segment-prefetch`, `purpose: prefetch`, `sec-purpose: .*prefetch.*`) nas 4 rotas protegidas (`/anunciante/:path*`, `/criador/:path*`, `/admin/:path*`, `/termos/aceitar`).
  - `web/next.config.ts:3-9, 28-38`: `rewrites().beforeFiles` aplica exatamente os mesmos 4 caminhos e os mesmos 4 predicados de cabeçalho, redirecionando internamente para `/sessao/prefetch` antes de qualquer página protegida ser renderizada (sem brecha de bypass de autenticação por cabeçalho de prefetch forjado).
  - `web/src/app/sessao/prefetch/route.ts:3-8`: responde `204 No Content` com `Cache-Control: private, no-store`, sem `Set-Cookie` e sem chamadas à API.
  - Defesa em profundidade em `web/src/proxy.ts:10-20, 44, 63-74`: mesmo que uma requisição de prefetch chegue ao `proxy`, `isPrefetch()` retorna `skipPrefetch()` (`204`, `private, no-store`, sem `Max-Age=0`) para sessão ausente, token expirado ou `401` em `/accounts/me`.
  - Navegação real (`toLogin` em `web/src/proxy.ts:76-84`): em transições do cliente (`next-url`), responde `204` + `Set-Cookie: Max-Age=0` + `private, no-store` para forçar navegação de documento (limpando "Sair" no `RootLayout`); em navegação de documento, responde `303` para `/entrar` com `Max-Age=0` e sem vazar `0.0.0.0`.
- **Matriz verificada ao vivo contra `web/.next/standalone/server.js` (`HOSTNAME=0.0.0.0`, cabeçalhos de proxy `Host`/`X-Forwarded-*`):**
  - **Prefetch × (token válido | expirado renovável | adulterado | ausente) × (rotas `/admin`, `/admin/contas`, `/admin/contas/abc`, `/anunciante/perfil`, `/criador/boas-vindas`, `/termos/aceitar`) × 4 cabeçalhos de prefetch (96 combinações):** todas devolveram `204`, `Cache-Control: private, no-store`, zero `Set-Cookie` e zero chamadas à API.
  - **Navegação × token válido:** `/admin/contas` → `200` (`private, no-store`); `/admin` → `303 /admin/contas`; `/criador/boas-vindas` → `200`; não-admin em `/admin/contas` → `403` (`private, no-store`, cookie preservado).
  - **Navegação (documento e RSC) × token expirado renovável:** `POST /auth/refresh` renova o token, grava o novo cookie selado com refresh rotacionado (`private, no-store`), `authorizeAdmin` valida com o novo token e os Server Components (`/admin/contas` e `/criador/boas-vindas`) recebem o novo `accessToken` e respondem `200`.
  - **Navegação (documento e RSC) × sessão ausente/adulterada/refresh revogado/401 em `/accounts/me`:** documento devolve `303 /entrar` + `Max-Age=0` (sem `0.0.0.0`); transição RSC (`Next-Url`) devolve `204` + `Max-Age=0`; 401 em página não-admin passa por `/sessao/expirada` (`204` sem limpar em `RSC: 1`, `303 /entrar` + `Max-Age=0` no documento).
- **`web/next.config.ts` (cabeçalhos e logs):** intactos em relação à tentativa 2 — `poweredByHeader: false`, `logging.incomingRequests.ignore: [/^\/(confirmar-email|redefinir-senha|admin)(?:[/?]|$)/]`, e `headers()` mantendo `Referrer-Policy: no-referrer` e `Cache-Control: private, no-store` em `/confirmar-email`, `/redefinir-senha` e `/entrar/segundo-fator` (conferido ao vivo no servidor standalone).

### Bloqueante 2 (`ae0a9e4`, task 2.0 — mutante M5 em `LoginAttempts.cs:48`): RESOLVIDO

- `tests/InflueConnect.EndToEndTests/Accounts/HardeningAttemptCacheIsolationTest.cs:107-123` adicionou `LoginAttemptsLocksOriginAgainAfterClear`, exercitando o host real e `POST /api/v1/auth/login`: confirma o bloqueio inicial (`429 ACCOUNTS_TOO_MANY_ATTEMPTS`, `Retry-After: 15m`), chama `ILoginAttempts.Clear(VictimEmail)`, executa 5 novas falhas (`401 ACCOUNTS_INVALID_CREDENTIALS`) e confirma novo bloqueio na 6ª tentativa (`429 ACCOUNTS_TOO_MANY_ATTEMPTS`, `Retry-After: 15m`).
- Na execução isolada do sensor de discriminação (abaixo), a mutação M5 foi morta diretamente por essa asserção.

---

## Sensor de discriminação (10/10 mortos, 0 sobreviventes)

M5 foi reexecutada sobre `ae0a9e40440b0656b08de1e5515cefad03e50740` em `git worktree add --detach` temporário fora da árvore real (removido ao final; `HEAD`, árvore e `git status` confirmados inalterados). M1–M4 e M6–M10 são **reaproveitadas** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`), pois seus arquivos de produção não foram alterados.

| ID | Fatia / Critério | Arquivo e linha | Mutação comportamental | Suíte focalizada | Exit | Resultado |
|---|---|---|---|---|---:|---|
| M1 | H-1 / RF-10 (fail-closed) | `src/InflueConnect.Api/Extensions/ForwardedHeadersExtensions.cs:26` | Habilita `ForwardedHeaders.XForwardedFor` mesmo com `cidrs` vazio | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M2 | H-1 / RF-11 (ordem pipeline) | `src/InflueConnect.Api/Extensions/PipelineExtensions.cs:16-17` | Inverte `UseRateLimiter()` para depois de `UseMiddleware<AccountGate>()` | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M3 | H-2 / RF-14 (cache isolado 2FA) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/MfaAttempts.cs:9` | Troca `MfaAttemptCacheKey` para `LoginAttemptCacheKey` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M4 | H-2 / RF-12 (cache isolado `Clear`) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:12` | Troca `LoginResetCacheKey` para `LoginAttemptCacheKey` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M5 | H-1+H-2 / RF-10 + RN-08 (re-bloqueio pós-`Clear`) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:48` | Troca `Reset = ResetOf(normalizedEmail)` por `Reset = 0` | `EndToEnd=Accounts - Hardening Access` (9 testes) | 2 | **Morto** (1/9 falhou: `LoginAttemptsLocksOriginAgainAfterClear` em `HardeningAttemptCacheIsolationTest.cs:122` — recebeu `401` em vez de `429`) |
| M6 | H-2 / RF-13 (suspensão invalida 2FA) | `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/SuspendAccount/SuspendAccount.cs:31` | Omite `await mfaChallenges.InvalidateAccountAsync(...)` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M7 | H-3 / RF-16 (retry Resend) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsEmailExtensions.cs:46` | Desabilita predicado `AbsolutePath == "/emails"` no retry | `Integration=Accounts - Hardening Robustness` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M8 | H-3 / RF-18 (404 admin) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:123` | Troca `ACCOUNTS_NOT_FOUND` para `ACCOUNTS_WRONG_CODE` | `EndToEnd=Accounts - Hardening Robustness` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M9 | H-4 / RF-19 (Sentry IP `X-Real-IP`) | `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:31` | Remove `"X-Real-IP"` de `SensitiveRequestHeaders` | `Integration=Observability - Privacy` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M10 | H-4 / RF-19 (Sentry transações) | `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:165` | Remove `ScrubRequest(transaction.Request)` em `SetBeforeSendTransaction` | `Integration=Observability - Privacy` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |

**Limitação declarada:** o frontend Next.js não possui suíte automatizada de testes em `web/package.json`; a validação da camada web baseia-se em lint/typecheck/build, revisão estática, build da imagem Docker `web` e na bateria ao vivo contra o servidor standalone registrada acima.

---

## Bloqueantes (0)

Nenhum.

---

## Recomendações (11 — não bloqueantes)

Mantidas as 11 recomendações não bloqueantes da tentativa 2 (`run.568Vxgah`), sem novas recomendações bloqueantes ou estruturais nesta rodada:

1. **Paridade de cabeçalhos de IP no Caddy e Sentry (`deploy/proxy/Caddyfile:35-48, 54-58` e `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:25-38`):** ampliar a remoção para `Cf-Connecting-Ipv6`, `Cf-Pseudo-Ipv4`, `True-Client-Ip`, `Forwarded`, `X-Client-Ip` e `X-Original-For` no Caddy e considerar allowlist + `SetBeforeBreadcrumb` no Sentry.
2. **Dívida pré-existente em `SensitiveQuery.cs:14-16` (fora do diff):** usar `StringComparison.OrdinalIgnoreCase` na filtragem de parâmetros de query sensíveis.
3. **`SentryPrivacyTest.cs:125-132`:** complementar com teste da transação HTTP automática do `SentryTracingMiddleware`.
4. **`HardeningAttemptCacheIsolationTest.cs:53-75`:** reafirmar saturação antes das falhas de MFA (ou isolar teste unitário) para independência da compactação assíncrona do `MemoryCache`.
5. **Helpers de teste (`HardeningAttemptCacheIsolationTest.cs:125-127`, `HardeningOriginLockoutTest.cs:56-58`, `AdminMfaTest.cs:255-285`):** descartar factory intermediária de `WithRateLimit(1000)` e compartilhar `Totp`/`WrongCode`.
6. **Conformidade incremental com `DESIGN.md` (`web/src/app/globals.css` e `web/src/app/termos/terms-documents.tsx:29-32`):** alinhar `--border` para `#e9ded3`, migrar tokens para `--color-*`/`--space-*`, adotar anel duplo `:focus-visible` e revisar altura de linha do link inline nos termos.
7. **`web/src/app/session-cookie.ts:47`:** trocar `data.length < tagEnd` por `<= tagEnd` (já descartado sem 500 pelo `try/catch`).
8. **`web/src/app/pending-mfa.ts:21, 48-53`:** projetar `{ challengeToken, enrollmentRequired, expiresAt }` sem expor `expiryTimer` em `readPendingMfa()` e considerar teto de entradas no `Map`.
9. **`src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:118-125`:** restringir `admin.MapFallback("/{**path}", ...)` a `/admin/accounts` quando novos sub-recursos administrativos forem criados.
10. **`web/src/app/google-login-action.ts:49-73` e `work/cap-001-cadastro-acesso/api-contract.yaml` (1.0.1):** documentar `429` em `/auth/google-login`, `/auth/refresh` e `/accounts/email-confirmations` na próxima revisão do contrato e exibir `Retry-After` em `googleProblem()`.
11. **Operação / defesa em profundidade:** (a) não publicar registro `AAAA` no Cloudflare sem IPv6 nativo no Docker Engine (`docs/foundation/plataforma.md:79-85`); (b) restringir `Network__TrustedProxies` no `.env` da VPS às subnets exatas de `edge` e `internal` (`deploy/.env.deploy.example:61`); (c) usar `crypto.timingSafeEqual` em `web/src/app/sessao/expirada/route.ts:12` e incluir `sessao/expirada` em `web/next.config.ts:16`; (d) unificar `contato@influeconnect.com.br` nos avisos de suspensão quando o domínio definitivo entrar em uso; (e) atualizar `"updated"` em `docs/product/flow-state.json:4`.
