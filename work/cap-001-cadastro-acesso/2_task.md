---
status: pending
task_kind: vertical
blocked_by: ["1.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Session" --minimum-expected-tests 12'
gate_expect: "12 testes de ponta a ponta passam (exit 0); menos que 12 selecionados → exit 9; nenhum → exit 8"
---

# 2.0 Entrar, sair e manter a sessão na web

**Fatia:** V-02 · **Cobre:** RF-02 (reenvio), RF-05, RN-07, RN-08 (bloqueio), RN-10 (login de conta suspensa), RN-15 · **Spec:** `techspec.md#v-02-entrar-sair-e-manter-a-sessão-na-web`
· **ADR:** ADR-001, ADR-003

## Comportamento

Em `/entrar`, a pessoa informa e-mail e senha. A web chama `login` pela ação de servidor:

- **Credenciais corretas** de anunciante ou criador ativos: `200` com `type: session` (JWT de 15
  min com `sub` e `role`; token de renovação de 30 dias de uma nova família). A web guarda os
  tokens no cookie `HttpOnly` cifrado com AES-GCM (`SESSION_SECRET`) e redireciona:
  anunciante sem perfil vai para `/anunciante/perfil`, criador vai para `/criador/boas-vindas`.
- **Senha errada e e-mail inexistente:** a mesma resposta `401 ACCOUNTS_INVALID_CREDENTIALS`
  (RN-15).
- **Bloqueio:** a 6ª falha em 15 minutos para o mesmo e-mail responde `429 ACCOUNTS_TOO_MANY_ATTEMPTS`
  com `Retry-After`, **exista ou não** a conta. O bloqueio dura 15 minutos.
- **Conta suspensa:** `403 ACCOUNTS_ACCOUNT_SUSPENDED`, e a web mostra o canal de contato.
- **Papel `admin`:** recebe `type: mfaChallenge`. O fluxo completo está em 7.0; aqui só se garante
  que um admin **não** recebe sessão pelo login.

Renovação e saída:
- O middleware do Next renova o token de acesso perto da expiração (`refreshSession`), que rotaciona
  o token de renovação.
- Reapresentar um token de renovação já usado revoga **a família inteira** e responde
  `401 ACCOUNTS_REFRESH_TOKEN_INVALID`. A web apaga o cookie e manda para `/entrar`.
- `logout` revoga o token de renovação informado (`204`), e a web apaga o cookie.

Rotas autenticadas:
- `getCurrentAccount` devolve a conta atual. A área logada mostra o aviso de e-mail não confirmado,
  com o botão de reenvio.
- **Reenvio da confirmação** (movido da 1.0 por exigir sessão, ajuste aprovado em 2026-12-06):
  `resendEmailConfirmation` grava `contas.confirmacao_email_solicitada.v1` e responde `202`. O
  handler no Worker emite um novo token de confirmação (48 h) e envia o e-mail, e o link anterior
  deixa de valer. Com o e-mail já confirmado, a chamada não tem efeito.
- O **gate de conta** passa a valer: toda chamada autenticada consulta a fachada pública do
  `Accounts`. Um token de acesso ainda válido de conta suspensa recebe
  `403 ACCOUNTS_ACCOUNT_SUSPENDED` na próxima chamada.
- A fachada `IAccountsModuleContract` passa a expor o estado de acesso da conta (papel, situação,
  e-mail confirmado, termos em dia). É contrato para as próximas capacidades.
- Rotas sem token recebem `401 ACCOUNTS_UNAUTHENTICATED`.
- O rate limiter por IP passa a valer nas rotas públicas de `/auth` e `/accounts`.

## Fora do escopo desta task

Nova versão de termos e o bloqueio por termos (6.0); fluxo de 2FA do admin (7.0); recuperação de
senha (3.0).

## Decisões fechadas

- TD-02, TD-04 e TD-08 de `techspec.md`; ADR-003 (sessão web em cookie, token no mobile).
- Contador de tentativas em memória, coerente com a premissa de instância única do baseline (ver Riscos da TechSpec).
- Expiração de tokens com `TimeProvider` injetado.

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Api/Program.cs` e `src/InflueConnect.Api/Extensions/PipelineExtensions.cs` (autenticação JWT, autorização, rate limiter e gate de conta antes de `MapApiEndpoints`)
- **modificar:** `src/InflueConnect.Api/ApiModels/Responses/ResultExtensions.cs` (401, 403 e 429 com `Retry-After`)
- **modificar:** `src/InflueConnect.SharedKernel/Results/ErrorType.cs` (tipos de erro correspondentes)
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Contracts/IAccountsModuleContract.cs` (estado de acesso da conta)
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (endpoints da fatia)
- **modificar:** `docker-compose.yml` e `.env.example` (`Auth__Jwt__*`, `SESSION_SECRET`)
- **modificar:** `web/src/app/layout.tsx` (cabeçalho de sessão, sair)
- **ref:** `src/InflueConnect.Api/Authorization/Roles.cs` e `Policies.cs`
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`login`, `refreshSession`, `logout`, `getCurrentAccount`, `resendEmailConfirmation`)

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Session" --minimum-expected-tests 12`
- [ ] Anunciante e criador entram e chegam à sua área; recarregar depois de 15 minutos continua logado.
- [ ] Senha errada e e-mail inexistente produzem a mesma resposta; a 6ª falha responde `429` com `Retry-After` nos dois casos.
- [ ] Conta suspensa não entra; um token de acesso válido dela recebe `403` na próxima chamada.
- [ ] Admin não recebe sessão pelo login (recebe `mfaChallenge`).
- [ ] Reuso de token de renovação revoga a família; sair apaga o cookie e revoga o token.
- [ ] Nenhum token aparece no JavaScript do navegador (cookie `HttpOnly`).
- [ ] Depois de um reenvio pela área logada, o link anterior é recusado e o novo confirma.
