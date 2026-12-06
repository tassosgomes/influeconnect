---
status: in_progress
task_kind: vertical
blocked_by: []
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Hardening Access" --minimum-expected-tests 6'
gate_expect: "6 testes de ponta a ponta passam (exit 0); menos que 6 → exit 9; nenhum → exit 8"
---

# 2.0 Fim de acesso e segundo fator contado por conta

**Fatia:** H-2 · **Cobre:** RF-12, RF-13, RF-14, RF-15, RN-17, RN-18, RN-19, RN-20 · **Spec:** `techspec.md#h-2` · **ADR:** ADR-003, ADR-004

## Comportamento

- **Redefinição de senha** (`resetPassword`): além de revogar os tokens de renovação, rotaciona
  `SessionVersion`. Um token de acesso emitido antes da redefinição recebe
  `401 ACCOUNTS_UNAUTHENTICATED` na próxima requisição, e o login com a nova senha funciona.
- **Suspensão** (`suspendAccount`): invalida os `MfaChallenge` abertos da conta. Verificar o código de
  um desafio aberto antes da suspensão responde `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED`, sem sessão.
- **2FA por conta de administrador:**
  - as falhas de código somam entre todos os desafios da conta;
  - **10 falhas em 15 minutos** bloqueiam o login administrativo daquela conta por **15 minutos**,
    com `429 ACCOUNTS_TOO_MANY_ATTEMPTS` e `Retry-After`, mesmo abrindo um desafio novo;
  - acertar o código zera o contador.
- **Google** (`googleLogin`): a suspensão é checada antes de qualquer alteração. Uma conta suspensa
  responde `403 ACCOUNTS_ACCOUNT_SUSPENDED`, sem ligar o Google e sem confirmar o e-mail.

## Fora do escopo desta task

Origem real (1.0); robustez (3.0); privacidade (4.0).

## Decisões fechadas

- TD-H3 (contador em memória, mesmo padrão do `LoginAttempts`), usando `TimeProvider` injetado na janela.
- `SessionVersion` e a comparação no `AccountGate` já existem; esta task só passa a rotacionar a versão também na redefinição.

## Modificar / Referenciar

- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/ResetPassword/ResetPassword.cs`
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/SuspendAccount/SuspendAccount.cs`
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Application/Common/LoginIssuer.cs` e `.../UseCases/Accounts/VerifyMfa/VerifyMfa.cs`
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/GoogleLogin/GoogleLogin.cs`
- **ref:** `src/InflueConnect.Api/Authorization/AccountGate.cs`, `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs`

## Verificações do projeto

Cada comando roda separadamente; registre o exit code de cada um.

| Componente | Comando | Resultado esperado | Fonte |
|---|---|---|---|
| Backend .NET | `dotnet build InflueConnect.slnx --configuration Debug` | exit 0, 0 warnings | `.github/workflows/ci.yml` job backend |
| Backend .NET | `dotnet test InflueConnect.slnx --configuration Debug` | exit 0, suíte completa | `.github/workflows/ci.yml` job backend |
| Backend .NET | `bash scripts/db/check-pending-migrations.sh` | exit 0 | `.github/workflows/ci.yml` job backend |
| Backend .NET | `BASE_REF=origin/main bash scripts/ci/check-migrations-immutable.sh` | exit 0 | `.github/workflows/ci.yml` job backend (PR) |

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Hardening Access" --minimum-expected-tests 6`
- [ ] Token anterior à redefinição recebe `401`; o login com a nova senha funciona.
- [ ] Desafio aberto de conta suspensa responde `422`.
- [ ] A 11ª falha somada entre desafios bloqueia com `429` e `Retry-After`; um acerto antes disso zera o contador.
- [ ] `googleLogin` de conta suspensa não liga o Google nem confirma o e-mail.
