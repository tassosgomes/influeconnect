---
status: in_progress
task_kind: vertical
blocked_by: []
gate: 'dotnet test --project tests/InflueConnect.IntegrationTests --filter-trait "Integration=Accounts - Hardening Robustness" --minimum-expected-tests 2'
gate_expect: "2 testes de integração passam (exit 0); menos que 2 → exit 9; nenhum → exit 8"
---

# 3.0 Robustez de e-mail, sessão web e administração

**Fatia:** H-3 · **Cobre:** RF-16, RF-17, RF-18 · **Spec:** `techspec.md#h-3` · **ADR:** ADR-003, ADR-004

## Comportamento

- **Resend resiliente:** o cliente HTTP do Resend recebe o handler de resiliência padrão do time, com
  timeout e nova tentativa limitada. Um provedor lento além do timeout faz o envio falhar, a
  mensagem volta para a nova tentativa do outbox e outro evento pendente é processado em seguida.
  A chave de idempotência por evento continua sendo enviada.
- **Cookie de sessão:** a leitura valida o tamanho mínimo (IV + tag) e fixa o tamanho da tag antes de
  decifrar. Um cookie adulterado ou curto leva a `/entrar`, sem erro 500.
- **401 apaga o cookie:** quando a API responde `401` no proxy de renovação, na área logada ou nas
  ações de perfil e de administração, o cookie é apagado antes do redirecionamento, e o cabeçalho
  deixa de mostrar "Sair".
- **Memória limitada:** o `IMemoryCache` do módulo ganha limite de tamanho, e a web remove o desafio
  de 2FA pendente anterior ao gravar um novo.
- **404 consistente:** `GET /api/v1/admin/accounts/{texto-que-nao-e-uuid}` responde
  `404 ACCOUNTS_NOT_FOUND` em `application/problem+json`, com `traceId`, igual a um UUID inexistente.
  A `MapFallback` vazia do grupo admin deixa de responder 404 sem corpo. Este caso tem teste de ponta
  a ponta próprio no projeto EndToEnd (trait `EndToEnd=Accounts - Hardening Robustness`).

## Fora do escopo desta task

Origem real (1.0); fim de acesso (2.0); privacidade (4.0).

## Decisões fechadas

- Resiliência pelo mesmo mecanismo já usado no cliente do Google (`AccountsGoogleExtensions.cs`), conforme a skill `dotnet`.
- A evidência do adaptador real do Resend usa `HttpMessageHandler` controlado com atraso acima do timeout (regra de cliente de rede).

## Modificar / Referenciar

- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsEmailExtensions.cs`
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (limite do cache; 404 com corpo)
- **modificar:** `web/src/app/session-cookie.ts`, `web/src/proxy.ts`, `web/src/app/account-area.tsx`, `web/src/app/pending-mfa.ts`, actions de `web/src/app/anunciante/perfil/` e `web/src/app/admin/contas/[id]/`
- **ref:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsGoogleExtensions.cs`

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

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.IntegrationTests --filter-trait "Integration=Accounts - Hardening Robustness" --minimum-expected-tests 2`
- [ ] Resend acima do timeout: o envio falha, volta para nova tentativa e o próximo evento é processado.
- [ ] `GET /admin/accounts/nao-e-uuid` responde `404 ACCOUNTS_NOT_FOUND` em `problem+json` (teste EndToEnd).
- [ ] Cenário manual: cookie adulterado leva a `/entrar` sem 500; `401` apaga o cookie.
