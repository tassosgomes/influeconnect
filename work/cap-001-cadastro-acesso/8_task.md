---
status: pending
task_kind: vertical
blocked_by: ["7.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdminAccounts" --minimum-expected-tests 9'
gate_expect: "9 testes de ponta a ponta passam (exit 0); menos que 9 selecionados → exit 9; nenhum → exit 8"
---

# 8.0 Gestão de contas pelo administrador

**Fatia:** V-08 · **Cobre:** RF-09, RN-10, RN-11 · **Spec:** `techspec.md#v-08-gestão-de-contas-pelo-administrador`
· **ADR:** ADR-001, ADR-003

## Comportamento

Em `/admin/contas`, o admin consulta as contas com `listAccountsAdmin`: paginação `_page` e
`_size`, filtros por papel, situação e e-mail (contém, sem diferenciar maiúsculas). Em
`/admin/contas/[id]`, `getAccountAdmin` mostra os dados da conta e o histórico de ações, da mais
recente para a mais antiga.

**`suspendAccount`** com motivo:
- Na conta ativa: registra a `AdminAction` (autor, momento, motivo), revoga todos os tokens de
  renovação da conta, grava `contas.conta_suspensa.v1` e responde `200` com o detalhe. O handler
  envia o e-mail de aviso.
- A partir da próxima requisição, a pessoa recebe `403 ACCOUNTS_ACCOUNT_SUSPENDED` (gate de 2.0),
  inclusive com um token de acesso ainda válido, e a renovação é recusada.
- Sem motivo: `400 ACCOUNTS_VALIDATION_ERROR`.
- Na própria conta: `422 ACCOUNTS_CANNOT_SUSPEND_SELF`.
- Em conta já suspensa: `422 ACCOUNTS_ALREADY_SUSPENDED`.

**`reactivateAccount`** com motivo:
- Na conta suspensa: registra a ação, grava `contas.conta_reativada.v1`, envia o aviso e devolve o
  acesso.
- Em conta ativa: `422 ACCOUNTS_NOT_SUSPENDED`.

## Fora do escopo desta task

Ocultar a vitrine do criador suspenso (CAP-002 e CAP-004 consomem `conta_suspensa.v1`).

## Decisões fechadas

- RN-10 e RN-11; o motivo da suspensão **não** entra no payload do evento (LGPD, `techspec.md` Eventos internos).

## Modificar / Referenciar

- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (endpoints `/admin/accounts`)
- **modificar:** `src/InflueConnect.Worker/Program.cs` (handlers de `conta_suspensa` e `conta_reativada`, se o registro não for por varredura)
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`listAccountsAdmin`, `getAccountAdmin`, `suspendAccount`, `reactivateAccount`)

## Verificações do projeto

Cada comando roda separadamente; registre o exit code de cada um.

| Componente | Comando | Resultado esperado | Fonte |
|---|---|---|---|
| Backend .NET | `dotnet build InflueConnect.slnx --configuration Debug` | exit 0, 0 warnings (TreatWarningsAsErrors) | `.github/workflows/ci.yml` job backend |
| Backend .NET | `dotnet test InflueConnect.slnx --configuration Debug` | exit 0, toda a suíte (Architecture, Unit, Integration, EndToEnd) | `.github/workflows/ci.yml` job backend |
| Backend .NET | `bash scripts/db/check-pending-migrations.sh` | exit 0, nenhum modelo com mudança pendente | `.github/workflows/ci.yml` job backend |
| Backend .NET | `BASE_REF=origin/main bash scripts/ci/check-migrations-immutable.sh` | exit 0, nenhuma migração existente alterada | `.github/workflows/ci.yml` job backend (PR) |
| Web Next.js | `npm --prefix web ci --ignore-scripts` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run lint` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run typecheck` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run build` | exit 0 | `.github/workflows/ci.yml` job web |

A web não tem runner de testes automatizados na fundação. A jornada de UI desta fatia é comprovada
pelo cenário manual em "Pronto quando" e pelos checks estáticos acima (ver Verificação herdada em
`tasks.md`).

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdminAccounts" --minimum-expected-tests 9`
- [ ] Os filtros e a paginação devolvem as contas esperadas.
- [ ] Suspender: o token de acesso existente da conta passa a receber `403`, a renovação é recusada, o e-mail de aviso sai e a ação aparece no histórico.
- [ ] Suspender sem motivo responde `400`; suspender a si mesmo responde `422`.
- [ ] Reativar devolve o acesso e registra a ação.
