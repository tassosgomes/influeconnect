---
status: pending
task_kind: vertical
blocked_by: ["2.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Google" --minimum-expected-tests 7'
gate_expect: "7 testes de ponta a ponta passam (exit 0); menos que 7 selecionados → exit 9; nenhum → exit 8"
---

# 5.0 Cadastro e entrada com Google

**Fatia:** V-05 · **Cobre:** RF-03, RN-01, RN-02, RN-03, RN-05, RN-06 · **Spec:** `techspec.md#v-05-cadastro-e-entrada-com-google`
· **ADR:** ADR-001, ADR-003

## Comportamento

Em `/cadastro` e `/entrar`, o botão "Continuar com Google" (Google Identity Services, com
`NEXT_PUBLIC_GOOGLE_CLIENT_ID`) obtém o ID token. A ação de servidor chama `googleLogin`, e a API
valida o token pela porta do Google: assinatura, `iss`, `aud` entre os `Google__ClientIds`, `exp` e
`email_verified`. Token inválido responde `401 ACCOUNTS_GOOGLE_TOKEN_INVALID`.

**Conta encontrada** (pelo login externo ou pelo e-mail normalizado):
- liga o Google, se ainda não estiver ligado (DP-02);
- marca o e-mail como confirmado, gravando `email_confirmado.v1` se mudou;
- aplica as mesmas regras do login: suspensa recebe `403`, `admin` recebe `mfaChallenge`;
- os outros papéis recebem a sessão.

**Conta não encontrada, sem `signup`:** `422 ACCOUNTS_GOOGLE_SIGNUP_REQUIRED`. A web abre a etapa de
papel, maioridade e termos e repete a chamada.

**Conta não encontrada, com `signup`:**
- valida a maioridade e a versão dos termos (os mesmos `code` de 1.0);
- cria a conta com e-mail confirmado, credencial sem senha e login externo;
- grava `conta_criada.v1` com método `google`, sem e-mail de confirmação;
- emite a sessão.

Uma conta de e-mail e senha que entra com Google passa a mostrar `loginMethods: [password, google]`.

## Fora do escopo desta task

Login do MAUI (fora do MVP); configuração do client ID real do Google pelos sócios.

## Decisões fechadas

- Contrato: Google por ID token enviado pelo cliente (`contracts.md`, decisões novas).
- **Incerto na TechSpec:** a API da biblioteca de validação do ID token precisa ser conferida na documentação durante a implementação. Os requisitos de validação são fixos.
- Nos testes, a porta do Google é substituída por fake. O adaptador real precisa de evidência própria: um teste do adaptador com chaves e token assinados controlados no teste (regra 11).

## Modificar / Referenciar

- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (endpoint e porta do Google)
- **modificar:** `docker-compose.yml` e `.env.example` (`Google__ClientIds`, `NEXT_PUBLIC_GOOGLE_CLIENT_ID`)
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`googleLogin`)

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
| Docker | `docker compose config --quiet` | exit 0 | `.github/workflows/ci.yml` job docker |

A web não tem runner de testes automatizados na fundação. A jornada de UI desta fatia é comprovada
pelo cenário manual em "Pronto quando" e pelos checks estáticos acima (ver Verificação herdada em
`tasks.md`).

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Google" --minimum-expected-tests 7`
- [ ] O primeiro acesso sem `signup` pede papel, maioridade e termos; com `signup`, cria a conta e entra.
- [ ] O acesso recorrente entra direto; conta de e-mail e senha fica com os dois métodos.
- [ ] Token inválido responde `401`; conta suspensa responde `403`; admin recebe `mfaChallenge`.
- [ ] O adaptador real rejeita token com audiência errada ou expirado, num teste com chaves controladas.
