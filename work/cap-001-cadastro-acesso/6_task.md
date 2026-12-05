---
status: pending
task_kind: vertical
blocked_by: ["2.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Terms" --minimum-expected-tests 6'
gate_expect: "6 testes de ponta a ponta passam (exit 0); menos que 6 selecionados → exit 9; nenhum → exit 8"
---

# 6.0 Aceite de nova versão dos termos

**Fatia:** V-06 · **Cobre:** RF-07, RN-03, RN-04 · **Spec:** `techspec.md#v-06-aceite-de-nova-versão-dos-termos`
· **ADR:** ADR-001, ADR-003

## Comportamento

Uma nova `TermsVersion` vigente é publicada por migração de dados. A partir daí:

- Qualquer chamada autenticada de quem aceitou a versão anterior recebe
  `403 ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED` pelo gate de conta.
- Ficam liberadas apenas `getCurrentAccount` (que mostra `terms.upToDate: false`), `acceptTerms` e
  `logout`.
- A web leva a pessoa a `/termos/aceitar`, que mostra o texto da versão vigente em
  `/termos/[versao]`.
- `acceptTerms` com a versão vigente registra o aceite, grava `contas.termos_aceitos.v1` e responde
  `204`. As chamadas voltam a funcionar.
- `acceptTerms` com outra versão responde `422 ACCOUNTS_TERMS_VERSION_OUTDATED`.
- Recusar significa sair: a página oferece "sair", que chama `logout`.

## Fora do escopo desta task

Ferramenta administrativa para publicar termos (publicação por migração de dados no MVP).

## Decisões fechadas

- TD-04 (gate por requisição). As operações liberadas estão definidas no contrato (premissas).

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Api/Extensions/PipelineExtensions.cs` (regra de termos no gate, com as três exceções)
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (endpoint `acceptTerms`)
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`acceptTerms`, `getCurrentAccount`)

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Terms" --minimum-expected-tests 6`
- [ ] Depois de publicada uma versão nova, uma chamada autenticada qualquer responde `403 ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED`.
- [ ] `getCurrentAccount`, `acceptTerms` e `logout` funcionam com os termos pendentes.
- [ ] Aceitar a versão vigente libera as chamadas; aceitar outra versão responde `422`.
- [ ] Cenário manual: publicar uma segunda versão de teste, entrar e passar por `/termos/aceitar`.
