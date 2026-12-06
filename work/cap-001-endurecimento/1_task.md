---
status: pending
task_kind: vertical
blocked_by: []
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Hardening Origin" --minimum-expected-tests 3'
gate_expect: "3 testes de ponta a ponta passam (exit 0); menos que 3 → exit 9; nenhum → exit 8"
---

# 1.0 Limite pela origem real, antes da checagem de conta

**Fatia:** H-1 · **Cobre:** RF-10, RF-11, RN-16, RN-21 · **Spec:** `techspec.md#h-1` · **ADR:** ADR-003, ADR-004

## Comportamento

Os limites de requisição das rotas públicas e o bloqueio por tentativas passam a usar a **origem
real** da pessoa:

- A API lê `X-Forwarded-For` **apenas** quando a conexão vem de um proxy listado em
  `Network__TrustedProxies` (lista de CIDR, vazia por padrão), com limite de um salto.
- Requisição direta com `X-Forwarded-For` forjado vale pelo endereço da conexão.
- Duas origens diferentes atrás do mesmo proxy confiável têm contadores separados: só quem excede
  recebe `429 ACCOUNTS_TOO_MANY_ATTEMPTS` com `Retry-After`.
- O rate limiter roda **antes** do `AccountGate`: um `429` numa rota autenticada não consulta a conta.
- A web copia o `X-Forwarded-For` recebido nas chamadas que faz à API pelo servidor, e não envia o
  cabeçalho quando ele não existe.
- O Caddy confia só nas faixas do Cloudflare para ler `CF-Connecting-IP` e envia aos upstreams um
  `X-Forwarded-For` com a origem resolvida, substituindo o valor recebido.
- `Network__TrustedProxies` aparece nos dois compose (local e deploy) e nos dois `.env` de exemplo.
  No deploy, o valor cobre as redes internas dos containers.

## Fora do escopo desta task

Fim de acesso e 2FA (2.0); robustez (3.0); privacidade (4.0). Distribuir contagem entre várias instâncias (fora do escopo, premissa de instância única).

## Decisões fechadas

- TD-H1 e TD-H2 de `techspec.md`: um salto confiável por vez; lista vazia por padrão.
- Incerto na TechSpec: confira na documentação o nome atual das opções de proxies confiáveis do ASP.NET Core 10 e as diretivas `trusted_proxies`/`client_ip_headers` do Caddy. O teste do cabeçalho forjado é a garantia.

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Api/Extensions/PipelineExtensions.cs` (cabeçalhos encaminhados no início; rate limiter antes do `AccountGate`)
- **modificar:** `src/InflueConnect.Api/Extensions/RateLimitingExtensions.cs` (partição pela origem resolvida)
- **modificar:** `web/src/app/accounts-api.ts` (repasse de `X-Forwarded-For`)
- **modificar:** `deploy/proxy/Caddyfile`, `deploy/docker-compose.deploy.yml`, `deploy/.env.deploy.example`, `docker-compose.yml`, `.env.example`
- **ref:** `/usr/local/sbin/influeconnect-firewall-cloudflare.sh` e `docs/foundation/plataforma.md` (faixas do Cloudflare)

## Verificações do projeto

Cada comando roda separadamente; registre o exit code de cada um.

| Componente | Comando | Resultado esperado | Fonte |
|---|---|---|---|
| Backend .NET | `dotnet build InflueConnect.slnx --configuration Debug` | exit 0, 0 warnings | `.github/workflows/ci.yml` job backend |
| Backend .NET | `dotnet test InflueConnect.slnx --configuration Debug` | exit 0, suíte completa | `.github/workflows/ci.yml` job backend |
| Backend .NET | `bash scripts/db/check-pending-migrations.sh` | exit 0 | `.github/workflows/ci.yml` job backend |
| Backend .NET | `BASE_REF=origin/main bash scripts/ci/check-migrations-immutable.sh` | exit 0 | `.github/workflows/ci.yml` job backend (PR) |
| Web Next.js | `npm --prefix web ci --ignore-scripts` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run lint` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run typecheck` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run build` | exit 0 | `.github/workflows/ci.yml` job web |
| Docker | `docker compose config --quiet` | exit 0 | `.github/workflows/ci.yml` job docker |
| Deploy | `DEPLOY_ENV=homolog GHCR_OWNER=x IMAGE_TAG=y ASPNETCORE_ENVIRONMENT=Staging POSTGRES_DB=a POSTGRES_USER=b POSTGRES_PASSWORD=c App__WebBaseUrl=https://h Auth__Jwt__SigningKey=ci-placeholder-signing-key-with-at-least-32-bytes SESSION_SECRET=s Email__From=f docker compose -f deploy/docker-compose.deploy.yml --profile migrate config --quiet` | exit 0 | `.github/workflows/ci.yml` job docker |
| Proxy | `caddy validate` do `deploy/proxy/Caddyfile` em `caddy:2-alpine`, com `APP_DOMAIN=exemplo.com.br` e certificado descartável montado em `/etc/caddy/certs` | `Valid configuration` | `docs/foundation/plataforma.md` |

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Hardening Origin" --minimum-expected-tests 3`
- [ ] Duas origens atrás de proxy confiável: só a que excede recebe `429`.
- [ ] Cabeçalho forjado sem proxy confiável é ignorado.
- [ ] `429` numa rota autenticada acontece sem consultar a conta.
- [ ] `caddy validate` passa com a nova configuração.
