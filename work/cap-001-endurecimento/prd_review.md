# Revisão Full do PRD — CAP-001 Cadastro e acesso: endurecimento

Run: run.sYPKp3Ou

- **Modo:** full (tentativa 4)
- **Branch:** `feat/cap-001-endurecimento`
- **base_ref:** `481dcf5b8612a4b3ca776dc05871b8501c89396c` (`origin/main`)
- **target_ref:** `origin/main` (`481dcf5b8612a4b3ca776dc05871b8501c89396c`)
- **validated_commit:** `5605c1a53e99c4ed8bca79408d7fadd38e39ac11`
- **validated_tree:** `c959560c1a97f3b001f34cc9d10573ba11d98af7`
- **Estabilidade da árvore:** `HEAD` (`5605c1a53e99c4ed8bca79408d7fadd38e39ac11`), árvore (`c959560c1a97f3b001f34cc9d10573ba11d98af7`) e `git status --porcelain` (` M work/cap-001-endurecimento/run-state.json`) permaneceram idênticos antes e depois de todos os checks de CI, da comparação do matcher compilado e da bateria ao vivo no servidor standalone.
- **Full anterior:** `run.npSabfUF` (APROVADA em `ae0a9e40440b0656b08de1e5515cefad03e50740`).
- **Bloqueantes abertos:** 0
- **Recomendações:** 11 (não bloqueantes)
- **Veredito:** FULL VALIDATION APROVADA

---

## Escopo alterado desde a tentativa 3 (`ae0a9e40440b0656b08de1e5515cefad03e50740..HEAD`)

A base `origin/main` (`481dcf5b8612a4b3ca776dc05871b8501c89396c`) não avançou desde a tentativa 3 e nenhum arquivo compartilhado de build/CI (`Directory.Build.*`, `Directory.Packages.props`, `global.json`, `nuget.config`, `contracts/`, compose, `.github/`) foi alterado. Confirmado por `git diff --name-status ae0a9e40440b0656b08de1e5515cefad03e50740..HEAD`:

- **Código alterado:** apenas `web/src/proxy.ts` (consolidação dos 4 blocos de `config.matcher` em um único `source` com alternância para atender ao gate de duplicação do SonarCloud na PR #14).
- **Artefatos operacionais:** `work/cap-001-endurecimento/3.0_task_review.md`, `work/cap-001-endurecimento/prd_review.md`, `work/cap-001-endurecimento/run-state.json`.

Conforme `roles/validator.md` ("Full a partir da segunda tentativa"), **Web (Next.js)** e **Docker (imagem `web`)** foram reexecutados integralmente sobre `5605c1a53e99c4ed8bca79408d7fadd38e39ac11`; **Backend (.NET 10)** tem evidência **reaproveitada** de `run.npSabfUF` (`ae0a9e40440b0656b08de1e5515cefad03e50740`), e **Contrato OpenAPI**, **Compose + imagens `api`/`worker`/`migrator`** e **Caddy** têm evidência **reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`).

---

## Matriz de evidência por componente (CI + Proxy + Runtime Web)

Fonte principal: `.github/workflows/ci.yml` (sem workflows reutilizáveis externos; `.github/workflows/deploy-production.yml` é apenas `workflow_dispatch`).

| Componente | Fonte | Passos obrigatórios e limites | Comando executado | Exit | Resultado |
|---|---|---|---|---:|---|
| Web (Next.js) | `ci.yml` job `web` | `npm ci --ignore-scripts` | `cd web && npm ci --ignore-scripts` | 0 | 426 pacotes, 0 vulnerabilidades |
| Web (Next.js) | `ci.yml` job `web` | Lint (`eslint .`) | `cd web && npm run lint` | 0 | 0 erros |
| Web (Next.js) | `ci.yml` job `web` | Typecheck (`tsc --noEmit`) | `cd web && npm run typecheck` | 0 | 0 erros |
| Web (Next.js) | `ci.yml` job `web` | Build de produção (sem runner de testes em `web/package.json`) | `cd web && npm run build` | 0 | Next.js 16.5.0 build OK (19 rotas + Proxy) |
| Web (matcher compilado + runtime standalone) | Evidência adicional do proxy (`RF-17`) | Equivalência estática do matcher compilado + ReDoS + bateria HTTP ao vivo em `web/.next/standalone/server.js` (`HOSTNAME=0.0.0.0`, cabeçalhos Caddy) | `node .../scratch/verify-proxy-matcher.mjs` + checagem de bordas `.rsc`/barras finais | 0 | 756 combinações estáticas 100% idênticas (`0.57ms` ReDoS); 30 caminhos protegidos (incl. `%20`/`%23`/`%3F`/`%2F`/`%C3%A7`/`%2523`/`.rsc`/`.segments`/`_next/data`), 8 barras finais, 6 bordas/maiúsculas/barras duplas, 13 rotas públicas/quase-colisões, 200 combinações de prefetch e fluxos de navegação doc/RSC: todos passaram |
| Docker (imagem `web`) | `ci.yml` job `docker` | Build da imagem `web` (`web/Dockerfile`, contexto `./web`) | `docker build -f web/Dockerfile -t influeconnect-web:ci ./web` | 0 | Imagem `influeconnect-web:ci` construída sem erros |
| Backend (.NET 10) | `ci.yml` job `backend` | Restore, build (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `BannedSymbols.txt`, `TsgCheckBannedPackages`), suíte agregada (273/273), `check-pending-migrations.sh`, `check-migrations-immutable.sh` | **Reaproveitada** de `run.npSabfUF` (`ae0a9e40440b0656b08de1e5515cefad03e50740`) | 0 | 0 warnings/errors; 273/273 passaram; 9 DbContexts limpos; migrations da base preservadas |
| Docker & Compose (`api`, `worker`, `migrator`, Compose) | `ci.yml` job `docker` | Validação dos 3 Compose + build de `api`, `worker`, `migrator` | **Reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`) | 0 | 3 Compose válidos; 3 imagens construídas sem erros |
| Contrato OpenAPI | `ci.yml` job `contracts` | Spectral `--fail-severity=error` sobre `work/**/api-contract.yaml` | **Reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`) | 0 | 0 erros, 1 warning pré-existente (`regions/.../municipalities`) |
| Proxy (Caddy 2) | `docs/foundation/plataforma.md` / `1_task.md` | Validação sintática e estrutural de `deploy/proxy/Caddyfile` | **Reaproveitada** de `run.568Vxgah` (`6fb83b13b773b71880563d5d3d4f6ce1adb94078`) | 0 | `Valid configuration` |
| Qualidade diff | — | Espaços em branco/conflitos | `git diff --check 481dcf5b8612a4b3ca776dc05871b8501c89396c..HEAD` | 0 | Limpo |
| GitHub PR #14 (observacional) | Checks remotos da PR #14 sobre `5605c1a` | `Backend`, `Web`, `OpenAPI`, `Docker`, `SonarCloud Code Analysis` | `gh pr checks 14` | 0 | 5/5 checks obrigatórios verdes (incl. SonarCloud); 2 pulados (`Publish`, `Deploy`) por evento `pull_request` |

**Passos não reproduzíveis localmente (fora do espelho completo do CI):**
- `publish-images` (`ci.yml:162-229`): exige evento `push` na `main`, variável `DEPLOY_ENABLED == 'true'` e credenciais GHCR.
- `deploy-homolog` (`ci.yml:231-258`) e `deploy-production.yml`: exigem ambientes `homolog`/`prod`, segredos SSH da VPS e imagem publicada no GHCR.
- SonarCloud Quality Gate: serviço externo não executável localmente (conferido verde de forma observacional em `gh pr checks 14`).
- Contas externas (Resend, Google OAuth, Sentry real): verificadas com fakes/adaptadores controlados.

---

## Verificação da mudança em `web/src/proxy.ts` (equivalência do matcher compilado)

### Análise estática e prova de equivalência

Em `web/src/proxy.ts:86-98`, os 4 objetos anteriores (`/anunciante/:path*`, `/criador/:path*`, `/admin/:path*`, `/termos/aceitar`) foram consolidados em um único matcher com os mesmos 4 predicados `missing` (`next-router-prefetch`, `next-router-segment-prefetch`, `purpose: prefetch`, `sec-purpose: .*prefetch.*`):

- **Fonte:** `source: "/((?:anunciante|criador|admin)(?:/[^/#?]+)*|termos/aceitar)"`
- **Regex compilada** (idêntica em `web/.next/server/functions-config-manifest.json:28` e `web/.next/standalone/.next/server/functions-config-manifest.json:28`):
  `^(?:\/(_next\/data\/[^/]{1,}))?(?:\/((?:anunciante|criador|admin)(?:\/[^/#?]+)*|termos\/aceitar))(\.json|\.rsc|\.segments\/.+\.segment\.rsc)?[\/#\?]?$`
- **Regexes anteriores** compiladas por `getMiddlewareMatchers` do mesmo Next.js 16.5.0:
  - `^(?:\/(_next\/data\/[^/]{1,}))?\/(anunciante|criador|admin)(?:\/((?:[^\/#\?]+?)(?:\/(?:[^\/#\?]+?))*))?(\.json|\.rsc|\.segments\/.+\.segment\.rsc)?[\/#\?]?$`
  - `^(?:\/(_next\/data\/[^/]{1,}))?\/termos\/aceitar(\.json|\.rsc|\.segments\/.+\.segment\.rsc)?[\/#\?]?$`
- **Equivalência da linguagem regular:** com $\Sigma_0 = \texttt{[^/#?]}$, a cauda anterior `(?:/(\Sigma_0+ (?:/\Sigma_0+)*))?` aceita exatamente $(\texttt{/}\Sigma_0^+)^*$, idêntica a `(?:\/[^/#?]+)*`. O prefixo `_next/data`, o sufixo `(\.json|\.rsc|\.segments\/.+\.segment\.rsc)?[\/#\?]?` e os 4 filtros `missing` são idênticos. Em `next/dist/shared/lib/router/utils/middleware-route-matcher.js:15-26`, o resultado de `RegExp.exec` é usado apenas como booleano (sem leitura de grupos de captura), de modo que a troca de quantificador preguiçoso (`+?`) para guloso (`+`) não altera o conjunto de caminhos casados. Como cada iteração de `(?:\/[^/#?]+)*` começa por `/` e o corpo exclui `/`, não há ambiguidade nem backtracking exponencial (ReDoS: `0.57ms` em entradas adversariais de 20 mil caracteres).
- **Comparação automatizada:** 756 combinações (84 caminhos × 9 perfis de cabeçalhos) avaliadas via `getMiddlewareRouteMatcher` do Next.js 16.5.0 apresentaram **0 divergências** entre o matcher anterior e o novo.

### Verificação ao vivo no servidor standalone (`web/.next/standalone/server.js`)

Executada com `HOSTNAME=0.0.0.0`, cabeçalhos de proxy (`Host`, `X-Forwarded-Host`, `X-Forwarded-Proto: https`) e API HTTP local controlada:

- **Áreas protegidas com e sem subcaminho, caracteres codificados e rotas de dados/RSC (30 caminhos sem sessão):** `/anunciante`, `/anunciante/perfil`, `/anunciante/perfil/sub`, `/anunciante/foo%20bar`, `/anunciante/foo%23bar`, `/anunciante/foo%3Fbar`, `/anunciante/foo%2Fbar`, `/criador`, `/criador/boas-vindas`, `/criador/boas-vindas/sub`, `/criador/foo%23bar`, `/criador/foo%3Fbar`, `/admin`, `/admin/contas`, `/admin/contas/abc`, `/admin/contas/foo%20bar`, `/admin/contas/foo%23bar`, `/admin/contas/foo%3Fbar`, `/admin/contas/foo%2Fbar`, `/admin/contas/a%C3%A7%C3%A3o`, `/admin/contas/a%2523b`, `/admin/contas/abc?page=2&q=test`, `/termos/aceitar`, `/termos/aceitar?next=/admin`, `/admin/contas.rsc`, `/anunciante/perfil.rsc`, `/criador/boas-vindas.rsc`, `/termos/aceitar.rsc`, `/admin/contas.segments/_tree.segment.rsc` e `/_next/data/testbuild/admin/contas.json` — todos interceptados pelo proxy com `303`, `Set-Cookie: Max-Age=0`, zero chamadas à API, `Location: /entrar` (ou `x-nextjs-redirect: /_next/data/testbuild/entrar.json` no caminho `_next/data`) e sem vazamento de `0.0.0.0`.
- **Barras finais e bordas (8 barras finais + 6 bordas):** `/anunciante/`, `/anunciante/perfil/`, `/criador/`, `/criador/boas-vindas/`, `/admin/`, `/admin/contas/`, `/admin/contas/abc/`, `/termos/aceitar/` e barras duplas (`/admin//contas`, `/anunciante//perfil`) recebem `308` canônico do Next.js sem chamar a API, e o destino canônico é interceptado pelo proxy com `303 /entrar`; variantes maiúsculas (`/ADMIN/contas`, `/Anunciante/perfil`, `/Criador/boas-vindas`, `/Termos/aceitar`) respondem `404` sem chamar a API.
- **Rotas públicas e quase-colisões fora do proxy (13 caminhos sem sessão):** `/`, `/entrar`, `/cadastro`, `/confirmar-email`, `/esqueci-senha`, `/redefinir-senha`, `/termos/2026-12-01`, `/api/health/live` (`200`), `/entrar/segundo-fator` (`307` da página, sem `Max-Age=0`) e `/administracao`, `/anunciante-extra`, `/criador-extra`, `/termos/aceitar/extra` (`404`), nenhuma emitindo `Set-Cookie: Max-Age=0`.
- **Prefetch com token expirado, válido, revogado, adulterado e ausente (200 combinações = 5 estados × 5 variantes de cabeçalho de prefetch × 8 caminhos protegidos):** todos devolveram `204`, `Cache-Control: private, no-store`, zero `Set-Cookie` e zero chamadas à API.
- **Navegação real após prefetch (documento e RSC):** token expirado renovável executa `POST /auth/refresh`, grava cookie rotacionado (`private, no-store`), valida `/accounts/me` com o novo token e conclui `200` (tanto em documento quanto após o `307 ?_rsc=` em navegação cliente); refresh revogado limpa o cookie (`303 /entrar` no documento, `204` com `Next-Url`); não-admin em `/admin/contas` recebe `403` preservando cookie; admin em `/admin` redireciona `303 /admin/contas`; `401` em `/anunciante/perfil` segue para `/sessao/expirada`.

---

## Sensor de discriminação (10/10 mortos, 0 sobreviventes)

Todos os 10 mutantes do backend (M1–M10) permanecem **reaproveitados** (M5 de `run.npSabfUF` / `ae0a9e40440b0656b08de1e5515cefad03e50740`; M1–M4 e M6–M10 de `run.568Vxgah` / `6fb83b13b773b71880563d5d3d4f6ce1adb94078`), pois nenhum arquivo do backend foi alterado e não havia sobreviventes na tentativa anterior.

| ID | Fatia / Critério | Arquivo e linha | Mutação comportamental | Suíte focalizada | Exit | Resultado |
|---|---|---|---|---|---:|---|
| M1 | H-1 / RF-10 (fail-closed) | `src/InflueConnect.Api/Extensions/ForwardedHeadersExtensions.cs:26` | Habilita `ForwardedHeaders.XForwardedFor` mesmo com `cidrs` vazio | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M2 | H-1 / RF-11 (ordem pipeline) | `src/InflueConnect.Api/Extensions/PipelineExtensions.cs:16-17` | Inverte `UseRateLimiter()` para depois de `UseMiddleware<AccountGate>()` | `EndToEnd=Accounts - Hardening Origin` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M3 | H-2 / RF-14 (cache isolado 2FA) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/MfaAttempts.cs:9` | Troca `MfaAttemptCacheKey` para `LoginAttemptCacheKey` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M4 | H-2 / RF-12 (cache isolado `Clear`) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:12` | Troca `LoginResetCacheKey` para `LoginAttemptCacheKey` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M5 | H-1+H-2 / RF-10 + RN-08 (re-bloqueio pós-`Clear`) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs:48` | Troca `Reset = ResetOf(normalizedEmail)` por `Reset = 0` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** *(reaproveitada de `run.npSabfUF` / `ae0a9e4`)* |
| M6 | H-2 / RF-13 (suspensão invalida 2FA) | `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/SuspendAccount/SuspendAccount.cs:31` | Omite `await mfaChallenges.InvalidateAccountAsync(...)` | `EndToEnd=Accounts - Hardening Access` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M7 | H-3 / RF-16 (retry Resend) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsEmailExtensions.cs:46` | Desabilita predicado `AbsolutePath == "/emails"` no retry | `Integration=Accounts - Hardening Robustness` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M8 | H-3 / RF-18 (404 admin) | `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:123` | Troca `ACCOUNTS_NOT_FOUND` para `ACCOUNTS_WRONG_CODE` | `EndToEnd=Accounts - Hardening Robustness` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M9 | H-4 / RF-19 (Sentry IP `X-Real-IP`) | `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:31` | Remove `"X-Real-IP"` de `SensitiveRequestHeaders` | `Integration=Observability - Privacy` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |
| M10 | H-4 / RF-19 (Sentry transações) | `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:165` | Remove `ScrubRequest(transaction.Request)` em `SetBeforeSendTransaction` | `Integration=Observability - Privacy` | 2 | **Morto** *(reaproveitada de `run.568Vxgah` / `6fb83b1`)* |

**Limitação declarada:** o frontend Next.js (`web/package.json`) não possui suíte automatizada de testes comportamentais no repositório; portanto, o sensor de discriminação não se aplica à alteração isolada em `web/src/proxy.ts`. A validação da camada web baseia-se em lint/typecheck/build, build da imagem Docker `web`, comparação estática do matcher compilado e na bateria ao vivo contra o servidor standalone registrada acima.

---

## Bloqueantes (0)

Nenhum.

---

## Recomendações (11 — não bloqueantes)

Mantidas as 11 recomendações não bloqueantes de `run.npSabfUF` / `run.568Vxgah`, sem novas recomendações nesta rodada:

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
