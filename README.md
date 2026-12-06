# InflueConnect — Fundação (Fase 0)

Esqueleto arquitetural do produto **InflueConnect** (monólito modular em .NET 10 + worker dedicado +
web em Next.js App Router + PostgreSQL 18), seguindo `docs/product/architecture-baseline.md`,
`docs/adr/adr-001.md`, `adr-002.md`, `adr-003.md` e a skill `.claude/skills/dotnet`.

> Nenhuma capacidade de negócio foi implementada nesta fase. Divergências entre baseline e skill
> estão registradas em [`docs/foundation/notes.md`](docs/foundation/notes.md).

---

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/) (versão controlada por `global.json`)
- [Node.js 24+](https://nodejs.org/) e `npm`
- [Docker](https://docs.docker.com/) e Docker Compose v2+

---

## Estrutura de pastas

```text
.
├── .config/                         # dotnet-tools.json (dotnet-ef fixado na versão do EF Core)
├── .github/workflows/               # Pipeline de CI (backend, web, docker, deploy-vps TODO)
├── docs/
│   ├── adr/                         # ADRs 001, 002, 003
│   ├── foundation/                  # notes.md (divergências e notas da Fase 0)
│   └── product/                     # Visão, Domain Map, Baseline, Capabilities, flow-state.json
├── scripts/
│   ├── ci/                          # check-migrations-immutable.sh
│   └── db/                          # check-pending-migrations.sh, migrate-all.sh
├── src/
│   ├── InflueConnect.SharedKernel/          # SeedWork, Result<T>, exceções base, telemetria, LogSanitizer
│   ├── InflueConnect.Infra.Persistence/     # ModuleDbContext, Outbox no Postgres, UnitOfWork, OutboxHealthCheck
│   ├── InflueConnect.Infra.Observability/   # OpenTelemetry (OTLP) + ponto de configuração Sentry (sem PII)
│   ├── InflueConnect.Api/                   # Host HTTP Minimal API (/api/v1, problem+json, OpenAPI/Scalar, /health/*)
│   ├── InflueConnect.Worker/                # Host Worker (despacho/limpeza de outbox, /health/*)
│   └── Modules/                             # 9 módulos vazios, cada um com Contracts, Domain, Application, Infra.Data, Api
│       ├── Accounts/
│       ├── Billing/
│       ├── Connections/
│       ├── Creators/
│       ├── Discovery/
│       ├── Engagements/
│       ├── Escrow/
│       ├── Reputation/
│       └── Verification/
├── tests/
│   ├── InflueConnect.Tests.Common/          # BaseFixture (Faker pt_BR)
│   ├── InflueConnect.ArchitectureTests/     # ArchUnitNET: camadas + isolamento entre os 9 módulos
│   ├── InflueConnect.UnitTests/             # Testes unitários do SharedKernel
│   └── InflueConnect.IntegrationTests/      # Smoke test com Testcontainers (Postgres 18 + API /health/*)
├── web/                                     # Next.js (TypeScript, App Router): página inicial e /api/health/*
├── docker-compose.yml                       # Ambiente local: postgres, api, worker, web
├── .env.example                             # Template de variáveis (todas vazias; sem segredos)
└── InflueConnect.slnx                       # Solution .NET 10
```

---

## Subindo localmente com Docker Compose

1. Crie o arquivo `.env` a partir do template e preencha ao menos as credenciais locais do
   PostgreSQL (`POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`) e as chaves locais de sessão
   (`Auth__Jwt__SigningKey`, `SESSION_SECRET`). Execute `openssl rand -base64 32` uma vez para
   cada chave e grave os valores apenas no `.env`:

   ```bash
   cp .env.example .env
   ```

2. Suba o PostgreSQL primeiro e aplique as migrations de todos os 9 módulos (migrations **nunca**
   rodam no boot da API):

   ```bash
   docker compose up -d postgres
   dotnet tool restore
   ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=<POSTGRES_DB>;Username=<POSTGRES_USER>;Password=<POSTGRES_PASSWORD>" \
     bash scripts/db/migrate-all.sh
   ```

3. Prepare a caixa de saída de desenvolvimento e suba toda a stack:

   ```bash
   install -d -m 700 .mail-outbox
   WORKER_USER="$(id -u):$(id -g)" docker compose up --build
   ```

   O Worker grava os e-mails de cadastro em `.mail-outbox/`. Abra o link da mensagem no navegador
   para verificar a confirmação. Para envio pelo Resend, configure `Email__Mode=resend`, `Email__From`
   com um remetente verificado e `RESEND_API_KEY` no ambiente.

4. Endpoints disponíveis localmente:
   - **Web:** `http://localhost:3000` (`GET /api/health/live`, `GET /api/health/ready`)
   - **API:** `http://localhost:8080` (`GET /health/live`, `GET /health/ready`, `/api/v1`)
   - **OpenAPI + Scalar (Development):** `http://localhost:8080/openapi/v1.json` e `http://localhost:8080/scalar`
   - **Worker (probes):** `http://localhost:8081` (`GET /health/live`, `GET /health/ready`)

### Provisionar um administrador

Com a stack em execução e os termos vigentes publicados, rode o comando no container do Worker.

```bash
docker compose exec worker dotnet InflueConnect.Worker.dll provision-admin \
  --email admin@example.test --name "Pessoa Administradora"
```

O Worker envia o link de definição de senha pelo canal de e-mail configurado. No primeiro
acesso, a pessoa configura o autenticador pelo QR code e confirma o código de seis dígitos.

---

## Build e testes

### Backend (.NET 10)

```bash
dotnet tool restore
dotnet build InflueConnect.slnx
dotnet test InflueConnect.slnx
```

> Os testes de integração (`InflueConnect.IntegrationTests`) usam **Testcontainers** (`postgres:18`)
> e exigem o daemon Docker ativo (ou a variável `TEST_POSTGRES_CONNECTION` em Dev Containers).

Para validar que não há mudanças de modelo pendentes em nenhum dos 9 `DbContext`s:

```bash
bash scripts/db/check-pending-migrations.sh
```

### Web (Next.js)

```bash
cd web
npm install
npm run lint
npm run typecheck
npm run build
```

### Validação do Docker Compose

```bash
docker compose config
```
