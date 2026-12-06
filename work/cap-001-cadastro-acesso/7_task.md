---
status: pending
task_kind: vertical
blocked_by: ["3.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdminMfa" --minimum-expected-tests 8'
gate_expect: "8 testes de ponta a ponta passam (exit 0); menos que 8 selecionados → exit 9; nenhum → exit 8"
---

# 7.0 Acesso do administrador com segundo fator

**Fatia:** V-07 · **Cobre:** RF-08, RN-01, RN-09 · **Spec:** `techspec.md#v-07-acesso-do-administrador-com-segundo-fator`
· **ADR:** ADR-001, ADR-003

## Comportamento

A operação roda o **comando de provisionamento** no container do Worker com e-mail e nome:

- O comando cria a conta `admin` com e-mail confirmado, credencial **sem senha** e aceite
  operacional da versão vigente dos termos.
- Ele grava `recuperacao_senha_solicitada.v1`, e o admin recebe o e-mail "defina sua senha" (fluxo
  de 3.0).
- Nenhuma senha passa pelo terminal nem pelos logs.
- Não existe papel `admin` no cadastro.

Em `/entrar`, o admin informa e-mail e senha:
- `login` responde `mfaChallenge` (validade de 5 min, até 5 tentativas). `enrollmentRequired` fica
  verdadeiro enquanto o 2FA não estiver habilitado.
- Em `/entrar/segundo-fator`, no primeiro acesso, `enrollMfa` devolve a `otpauthUri` (emissor
  `InflueConnect`) e a web mostra o QR code. Se o 2FA já estiver habilitado,
  `422 ACCOUNTS_MFA_ALREADY_ENROLLED`.
- `verifyMfa` com código TOTP válido habilita o 2FA (primeiro acesso), consome o desafio e emite a
  sessão. A web leva o admin a `/admin/contas`.
- Código errado responde `401 ACCOUNTS_MFA_CODE_INVALID`. Esgotar as tentativas ou expirar o desafio
  responde `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED`.

As rotas `/admin/*` da API exigem a policy `RequireAdmin`. Anunciante ou criador recebe
`403 ACCOUNTS_FORBIDDEN`, e a web nega a área `/admin`.

## Fora do escopo desta task

Consulta e gestão de contas (8.0); 2FA opcional para anunciante e criador (fora do MVP).

## Decisões fechadas

- DP-06 (admins provisionados pela operação); ADR-003 (2FA obrigatório para admin).
- TD-03 (desafio como token próprio). Os testes geram o código TOTP a partir da chave devolvida no enrollment.
- Risco aceito: a chave TOTP fica em texto no armazenamento do Identity (ver Riscos da TechSpec).

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Worker/Program.cs` (ponto de entrada do comando de provisionamento)
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (endpoints de 2FA e grupo `/admin`)
- **ref:** `src/InflueConnect.Api/Authorization/Policies.cs` (`RequireAdmin`)
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`login`, `enrollMfa`, `verifyMfa`)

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdminMfa" --minimum-expected-tests 8`
- [ ] O provisionamento cria o admin e dispara o e-mail de definição de senha; nenhuma senha aparece no terminal.
- [ ] O admin com senha definida recebe o desafio, configura o autenticador e entra com o código.
- [ ] Código errado responde `401`; esgotar as tentativas invalida o desafio.
- [ ] Anunciante ou criador recebe `403` em `/admin/*`.
- [ ] Cenário manual com um aplicativo autenticador real.
