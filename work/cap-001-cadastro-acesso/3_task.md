---
status: in_progress
task_kind: vertical
blocked_by: ["2.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - PasswordReset" --minimum-expected-tests 6'
gate_expect: "6 testes de ponta a ponta passam (exit 0); menos que 6 selecionados → exit 9; nenhum → exit 8"
---

# 3.0 Recuperação de senha

**Fatia:** V-03 · **Cobre:** RF-06, RN-08, RN-15 · **Spec:** `techspec.md#v-03-recuperação-de-senha`
· **ADR:** ADR-001, ADR-003

## Comportamento

Em `/esqueci-senha`, a pessoa informa o e-mail e a web chama `requestPasswordReset`:

- A resposta é **sempre** `202`, com ou sem conta (RN-15).
- **Com conta:** grava `contas.recuperacao_senha_solicitada.v1`. O handler emite o token de
  redefinição (1 h; invalida os anteriores) e envia o e-mail com
  `{WEB_BASE_URL}/redefinir-senha?token=…`.
- **Conta criada só com Google:** o e-mail orienta a entrar com Google e oferece definir uma senha
  pelo mesmo link.

Em `/redefinir-senha`, a página lê o token, pede a nova senha e chama `resetPassword`:
- **Token válido e senha na regra:** a senha é definida, o token é consumido e **todos os tokens de
  renovação da conta são revogados** (`204`). As sessões abertas em outros dispositivos deixam de
  renovar.
- **Token usado, expirado ou substituído:** `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED`.
- **Senha fora da regra:** `422 ACCOUNTS_PASSWORD_POLICY`.

## Fora do escopo desta task

Provisionamento de admin, que reaproveita este fluxo (7.0).

## Decisões fechadas

- TD-03 e TD-05 de `techspec.md` (token próprio por propósito, gerado no handler).

## Modificar / Referenciar

- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (endpoints da fatia)
- **modificar:** `src/InflueConnect.Worker/Program.cs` (handler de `recuperacao_senha_solicitada`, se o registro não for por varredura)
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`requestPasswordReset`, `resetPassword`)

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - PasswordReset" --minimum-expected-tests 6`
- [ ] Pedido para e-mail com e sem conta responde igual; só o e-mail com conta recebe o link.
- [ ] Redefinir com token válido troca a senha, e a sessão aberta antes deixa de renovar.
- [ ] Token reutilizado responde `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED`; senha fora da regra responde `422 ACCOUNTS_PASSWORD_POLICY`.
- [ ] Conta só com Google recebe o e-mail orientando o login com Google e oferecendo definir senha.
