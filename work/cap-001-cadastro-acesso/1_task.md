---
status: pending
task_kind: vertical
blocked_by: []
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Register" --minimum-expected-tests 10'
gate_expect: "10 testes de ponta a ponta passam (exit 0); menos que 10 selecionados → exit 9; nenhum → exit 8"
---

# 1.0 Cadastro por e-mail e senha com confirmação

**Fatia:** V-01 · **Cobre:** RF-01, RF-02, RN-01, RN-02, RN-03, RN-05, RN-06, RN-08 (regra de senha), RN-15 · **Spec:** `techspec.md#v-01-cadastro-por-e-mail-e-senha-com-confirmação`
· **ADR:** ADR-001, ADR-003

## Comportamento

Um visitante abre `/cadastro`, escolhe **Anunciante** ou **Criador**, informa nome, e-mail e
senha, marca a declaração de maioridade e aceita a versão vigente dos termos (lida de
`getCurrentTerms`). A web chama `registerAccount`:

- **E-mail novo:** a conta nasce com o papel escolhido e e-mail não confirmado. O aceite registra a
  versão e o momento. `contas.conta_criada.v1` (método `password`) vai para o outbox na mesma
  transação. A resposta é `202` sem corpo.
- **E-mail já cadastrado:** nada é criado, `contas.cadastro_com_email_existente.v1` vai para o
  outbox e a resposta é **idêntica** (`202`, RN-15).
- **Maioridade não declarada:** `422 ACCOUNTS_ADULT_DECLARATION_REQUIRED`.
- **Versão de termos diferente da vigente:** `422 ACCOUNTS_TERMS_VERSION_OUTDATED`.
- **Senha com menos de 8 caracteres ou igual ao e-mail:** `422 ACCOUNTS_PASSWORD_POLICY`.
- **Corpo inválido:** `400 ACCOUNTS_VALIDATION_ERROR` com `errors` por campo.
- O `code` de qualquer erro desse grupo sai com prefixo `ACCOUNTS_`, inclusive os de validação e
  os inesperados (TD-07).

No Worker:
- O handler de `conta_criada` emite o token de confirmação (48 h; invalida os anteriores) e envia o
  e-mail com `{WEB_BASE_URL}/confirmar-email?token=…`.
- O handler de `cadastro_com_email_existente` envia o aviso, com links para `/entrar` e
  `/esqueci-senha`.
- Em desenvolvimento, o envio grava o e-mail em `.mail-outbox/`. Com `Email__Mode=resend`, o envio
  usa o Resend.

Confirmação e reenvio:
- `/confirmar-email` lê o token e chama `confirmEmail`: o e-mail fica confirmado (`204`) e
  `contas.email_confirmado.v1` é gravado.
- Link usado, expirado ou substituído responde `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED`, e a página
  oferece o reenvio.
- `resendEmailConfirmation` grava `contas.confirmacao_email_solicitada.v1` (`202`). O link anterior
  deixa de valer, e só o novo confirma.

Nenhum e-mail, nome ou token aparece no payload do outbox, nos logs ou nos traces. A query `token`
é removida dos traces, e as páginas `/confirmar-email` e `/redefinir-senha` usam
`Referrer-Policy: no-referrer`.

## Fora do escopo desta task

Login, sessão e qualquer tela logada (2.0); o aviso de e-mail não confirmado na área logada só
aparece quando houver sessão (2.0). Google (5.0). Perfil do anunciante (4.0).

## Decisões fechadas

- TD-01, TD-03, TD-05, TD-06 e TD-07 de `techspec.md` (Decisões Técnicas). Contrato `api-contract.yaml` 1.0.1.
- Eventos e percurso de dados sensíveis conforme `techspec.md` (Contratos e Fronteiras).
- Este é o primeiro caso de uso e o primeiro endpoint de negócio: o projeto `tests/InflueConnect.EndToEndTests` nasce aqui, conforme a skill `dotnet` (testing.md).
- Termos provisórios publicados como versão `2026-12-01` até a OD8.

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Api/ExceptionHandlers/GlobalExceptionHandler.cs` (prefixo de módulo no `code`, TD-07)
- **modificar:** `src/InflueConnect.Api/Extensions/ErrorHandlingExtensions.cs` (prefixo no erro inesperado padrão)
- **modificar:** `src/InflueConnect.Api/Extensions/ModulesExtensions.cs` (grupo do `Accounts` com a metadata de prefixo)
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (Identity no `AccountsDbContext`, portas, endpoints da fatia)
- **modificar:** `src/InflueConnect.Worker/Program.cs` (handlers de e-mail do `Accounts`)
- **modificar:** `tests/InflueConnect.ArchitectureTests/ConventionTest.cs` (linhas 18 e 34) e `tests/InflueConnect.ArchitectureTests/LayerDependencyTest.cs` (linha 86): remover `WithoutRequiringPositiveResults`
- **modificar:** `InflueConnect.slnx` (novo projeto de testes EndToEnd)
- **modificar:** `docker-compose.yml` e `.env.example` (`App__WebBaseUrl`, `Email__From`, `Email__Mode`, `API_BASE_URL`; pasta `.mail-outbox` em desenvolvimento)
- **modificar:** `.gitignore` (`.mail-outbox/`)
- **modificar:** `.github/workflows/ci.yml` (job de lint Spectral dos `work/**/api-contract.yaml`)
- **modificar:** `web/src/app/page.tsx` e `web/src/app/layout.tsx` (entrada para o cadastro)
- **ref:** `src/InflueConnect.Infra.Persistence/Outbox/*` (gravação no outbox na mesma transação; registro de handlers)
- **ref:** `src/InflueConnect.SharedKernel/SeedWork/IntegrationEvent.cs` (base dos eventos)
- **ref:** `src/InflueConnect.Infra.Observability/*` (filtro de PII; remoção da query `token`)
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`registerAccount`, `confirmEmail`, `resendEmailConfirmation`, `getCurrentTerms`)
- **ref:** `.claude/skills/dotnet/` (padrão do time)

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
| Contrato | `npx --yes @stoplight/spectral-cli lint work/cap-001-cadastro-acesso/api-contract.yaml --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` | exit 0 (1 aviso aceito, ver contracts.md) | job de lint de contrato criado na task 1.0 |

A web não tem runner de testes automatizados na fundação. A jornada de UI desta fatia é comprovada
pelo cenário manual em "Pronto quando" e pelos checks estáticos acima (ver Verificação herdada em
`tasks.md`).

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Register" --minimum-expected-tests 10`
- [ ] Cadastro com e-mail novo responde `202`, cria a conta e grava `conta_criada.v1`; o e-mail aparece em `.mail-outbox/` com o link para `/confirmar-email`.
- [ ] Cadastro com e-mail existente responde exatamente igual, não cria conta e grava `cadastro_com_email_existente.v1`.
- [ ] Maioridade, termos desatualizados, senha fora da regra e corpo inválido respondem os `code` do contrato.
- [ ] Abrir o link confirma o e-mail (`204`); o mesmo link de novo responde `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED`.
- [ ] Depois de um reenvio, o link anterior é recusado e o novo confirma.
- [ ] As três regras de arquitetura voltam a exigir resultados positivos e passam.
- [ ] Cenário manual: `docker compose up`, cadastrar em `http://localhost:3000/cadastro`, abrir o link do arquivo em `.mail-outbox/` e ver a confirmação.
