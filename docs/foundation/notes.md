# Notas da Fundação (Fase 0) — Divergências e Decisões

Este documento registra as divergências encontradas entre o **baseline arquitetural / ADRs**
(`docs/product/architecture-baseline.md`, `docs/adr/adr-001.md`, `adr-002.md`, `adr-003.md`) e a
**skill `dotnet`** (`.claude/skills/dotnet/SKILL.md` e referências).

Regra de precedência aplicada: **decisões de arquitetura do baseline e das ADRs vencem**; convenções
de código, pacotes, gates e layout vêm da skill `dotnet`.

---

## Divergências registradas

### 1. Mensageria: Outbox no Postgres sem broker externo vs RabbitMQ.Client 7

- **Baseline / ADR-001:** eventos de integração são publicados via outbox transacional no Postgres e
  despachados em processo pelo Worker. Não há broker externo no grupo inicial.
- **Skill `dotnet` (`SKILL.md`, `references/messaging.md`, `references/operations.md`):** exige
  `RabbitMQ.Client` 7 direto, projeto `Infra.Messaging/`, `RabbitMqTopologyInitializer`,
  `RabbitMqHealthCheck` e container `rabbitmq:4.3-management-alpine` no Compose.
- **Decisão aplicada (baseline vence):**
  - Nenhum container RabbitMQ no `docker-compose.yml` e nenhuma referência ao pacote
    `RabbitMQ.Client` nos projetos da fundação.
  - Cada módulo mantém sua tabela `outbox_messages` no próprio schema (`{schema}.outbox_messages`,
    conforme `references/solution-formats.md` e a regra de um schema por módulo do baseline).
  - `InflueConnect.Worker` executa `OutboxDispatcherWorker` (polling com `PeriodicTimer` e
    `FOR UPDATE SKIP LOCKED`, marcando processado com `CancellationToken.None`) entregando via
    `InProcessIntegrationEventDispatcher` aos `IIntegrationEventHandler<T>` registrados na DI.
  - Quando um módulo for extraído para serviço próprio (ex.: `Escrow`, mediante ADR), o despacho em
    processo é substituído por `RabbitMQ.Client` 7 sem alterar regras de negócio.

### 2. Cache distribuído: sem cache no início vs Valkey / StackExchange.Redis

- **Baseline:** *"Sem cache distribuído no início. Cache entra por necessidade medida."*
- **Skill `dotnet` (`SKILL.md`, `references/operations.md`):** lista `Valkey` via
  `StackExchange.Redis` e container `valkey/valkey:8.1-alpine` (observando que serviços não usados
  são removidos do Compose).
- **Decisão aplicada (baseline vence):**
  - Sem Valkey no `docker-compose.yml` e sem `StackExchange.Redis` na fundação.

### 3. Observabilidade: OpenTelemetry + Sentry vs somente OpenTelemetry + OTLP

- **Baseline:** exige **OpenTelemetry** (API, Worker e servidor do Next.js) **e** **Sentry** como
  destino de erros e traces, com envio de dados pessoais desligado e remoção de PII (LGPD).
- **Skill `dotnet` (`SKILL.md`, `references/operations.md`):** especifica apenas OpenTelemetry +
  OTLP, sem menção a Sentry.
- **Decisão aplicada (baseline vence):**
  - Mantemos OpenTelemetry + OTLP (tracing de ASP.NET Core filtrando `/health/*`, HttpClient, EF
    Core, Npgsql; métricas de runtime/HTTP; logs estruturados JSON com `traceId`).
  - Adicionamos o ponto de configuração do `Sentry.AspNetCore` em `InflueConnect.Infra.Observability`
    (ativado somente quando `Sentry:Dsn` / `SENTRY_DSN` estiver preenchido), com
    `SendDefaultPii = false` e `SetBeforeSend` removendo `User`, cookies, payload e headers
    sensíveis (`Authorization`, `Cookie`).

### 4. Tratamento de erros: `Result` explícito para regra de negócio vs exceções de domínio e campo `code` em `problem+json`

- **Baseline:** *"Dentro dos módulos, falha de regra de negócio é resultado explícito, não exceção.
  O tratamento global converte esse resultado em `422` com `code` estável, e falhas inesperadas em
  `500` sem detalhe interno."* Além disso, exige `application/problem+json` (RFC 9457) com `code` e
  `traceId`.
- **Skill `dotnet` (`references/architecture.md`):** usa `EntityValidationException` (422) e
  `NotFoundException` (404) via `GlobalExceptionHandler` e restringe `Result<T>` a integrações
  externas; o `ProblemDetails` padrão da skill usa `type`/`status` sem mencionar explicitamente o
  campo `code`.
- **Decisão aplicada (baseline vence, mantendo compatibilidade com os gates da skill):**
  - `InflueConnect.SharedKernel` expõe `Result`, `Result<T>` e `Error` (com `Code`, `Message` e
    `ErrorType`), e `InflueConnect.Api` expõe `ResultExtensions.ToProblemResult(...)` para converter
    falhas de regra de negócio em `422` (`application/problem+json`) com `code` e `traceId`.
  - Mantemos também `GlobalExceptionHandler : IExceptionHandler` tratando `ValidationException`
    (400 com `errors`), `NotFoundException` (404), `EntityValidationException` /
    `RelatedAggregateException` (422) e qualquer falha inesperada (500 sem detalhes internos), sempre
    preenchendo `code` e `traceId`.

### 5. Dois hosts (.NET API + .NET Worker) vs Host único

- **Baseline / ADR-001:** define duas unidades de execução backend a partir do mesmo código —
  **API** (HTTP) e **Worker** (jobs em segundo plano e despacho de outbox), cada container com
  health checks de vida e prontidão.
- **Skill `dotnet` (`references/solution-formats.md`):** ilustra apenas um projeto `ProjectName.Host`
  no diagrama de Monolito Modular.
- **Decisão aplicada (baseline vence):**
  - Criamos `src/InflueConnect.Api` (host HTTP com `/api/v1`, OpenAPI/Scalar em Development e
    `/health/live`, `/health/ready`) e `src/InflueConnect.Worker` (host dedicado aos
    `BackgroundService` do outbox, sem endpoints de negócio, expondo apenas `/health/live` e
    `/health/ready` na porta `8081` para probes de container).

### 6. `.env.example` para Docker Compose vs proibição de `.env` na aplicação

- **Baseline (ADR-002) e escopo da Fundação:** `docker-compose.yml` parametrizado por variáveis de
  ambiente com `.env.example` (todas as chaves vazias, nenhum segredo real).
- **Skill `dotnet` (`references/operations.md`):** *"Não use `.env` nem pacote para lê-lo."*
- **Decisão aplicada (conciliação com precedência do baseline):**
  - A aplicação .NET **não** lê `.env` nem referencia pacote de dotenv (usa apenas `appsettings*.json`
    sem segredos, variáveis de ambiente do processo/container e `dotnet user-secrets` em dev local).
  - O arquivo `.env.example` na raiz serve exclusivamente como template de variáveis de ambiente
    para o Docker Compose local, com todas as chaves vazias; `.env` está no `.gitignore`.

---

## Notas técnicas da fundação

- **Migração inicial por módulo:** cada um dos 9 módulos (`accounts`, `creators`, `verification`,
  `discovery`, `connections`, `engagements`, `billing`, `reputation`, `escrow`) possui seu próprio
  `DbContext`, sua tabela `__ef_migrations_history` dentro do próprio schema e sua migração inicial
  (`Initial`), que provisiona apenas o schema e a tabela técnica `outbox_messages` (nenhuma tabela
  ou regra de negócio).
- **Regras ArchUnitNET em Fase 0:** os testes de fronteira entre camadas (por módulo) e de
  isolamento entre todos os 72 pares ordenados de módulos rodam sem
  `WithoutRequiringPositiveResults()`. Apenas as 3 regras que miram artefatos de negócio ainda
  inexistentes na Fase 0 (`UseCases`, `Endpoints` e `Api` fora de `Api.Extensions`) usam
  `WithoutRequiringPositiveResults()` temporariamente — devem ser endurecidas assim que `CAP-001`
  introduzir o primeiro caso de uso e endpoint.
- **O que permanece pendente fora do código (Fase 0 / plataforma):**
  - Contratação e provisionamento da VPS (dev na Contabo já feito; produção a definir, ver ADR-004) (job `deploy-vps` no CI permanece desabilitado
    com `if: false`).
  - Provisionamento das contas/buckets externos (Cloudflare R2, Sentry, Resend, Stripe, Google
    OAuth) e rotina de backup cifrado com restauração testada.
  - Por isso, `docs/product/flow-state.json` mantém `foundation.status = "pending"` e
    `foundation.platform_ready = false`.
