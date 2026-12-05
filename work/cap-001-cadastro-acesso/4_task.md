---
status: pending
task_kind: vertical
blocked_by: ["2.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdvertiserProfile" --minimum-expected-tests 10'
gate_expect: "10 testes de ponta a ponta passam (exit 0); menos que 10 selecionados → exit 9; nenhum → exit 8"
---

# 4.0 Perfil do anunciante com segmento e região alvo

**Fatia:** V-04 · **Cobre:** RF-04, RN-12, RN-13, RN-14 · **Spec:** `techspec.md#v-04-perfil-do-anunciante-com-segmento-e-região-alvo`
· **ADR:** ADR-001, ADR-003

## Comportamento

Em `/anunciante/perfil`, o anunciante escolhe o segmento e a região alvo:

- `listAdvertiserSegments` devolve os 20 segmentos ativos da carga inicial definida na TechSpec
  (V-04). A lista não traz categorias proibidas nem campo livre.
- `listStates` devolve as 27 UFs, e `listMunicipalities` os municípios da UF. Os dois vêm do
  snapshot do IBGE versionado no repositório e ficam no módulo `Creators`, com erros
  `CREATORS_STATE_NOT_FOUND` e `CREATORS_INTERNAL_ERROR`.

`saveAdvertiserProfile` aceita três escopos de região:
- `national`;
- `state` com `stateCode`;
- `municipality` com `stateCode` e `municipalityCode`.

O `Accounts` valida o segmento e a região pela fachada pública do `Creators`, sem ler as tabelas
dele, e responde `200` com o perfil e o rótulo legível da região. Casos de erro:
- segmento inexistente ou inativo: `422 ACCOUNTS_SEGMENT_NOT_AVAILABLE`;
- município de outra UF, ou combinação de escopo incoerente: `422 ACCOUNTS_REGION_INVALID`;
- conta que não é anunciante: `403 ACCOUNTS_NOT_ADVERTISER`.

Na web:
- O perfil salvo aparece em `getCurrentAccount`.
- O anunciante sem perfil é levado a `/anunciante/perfil` depois do login e pode alterar o perfil
  depois.
- Os termos de uso exibem a declaração de que o anunciante não anuncia categorias proibidas
  (RN-13). O texto é o da versão provisória.

## Fora do escopo desta task

Sugestões de criadores pela região alvo (CAP-004).

## Decisões fechadas

- Junta do Domain Map: a lista de regiões pertence ao `Creators`, e o `Accounts` consome pela fachada (`techspec.md`, Interfaces entre fatias ou módulos).
- TD-09 (snapshot do IBGE). Segmentos como dado configurável por migração, sem tela.
- D15 e escopo de "produtos de saúde" do PRD (Questões em Aberto resolvidas).

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Api/Extensions/ModulesExtensions.cs` (grupo do `Creators` com prefixo `CREATORS_`)
- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs` (consultas de regiões)
- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Contracts/ICreatorsModuleContract.cs` (validação e rótulo de região)
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs` (endpoints da fatia)
- **ref:** `work/cap-001-cadastro-acesso/api-contract.yaml` (`listAdvertiserSegments`, `saveAdvertiserProfile`, `listStates`, `listMunicipalities`)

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdvertiserProfile" --minimum-expected-tests 10`
- [ ] Anunciante salva o perfil nos três escopos e o vê em `getCurrentAccount`, com o rótulo da região.
- [ ] Município de outra UF e segmento inativo respondem `422` com o `code` do contrato; criador recebe `403`.
- [ ] UF inexistente em `listMunicipalities` responde `404 CREATORS_STATE_NOT_FOUND`.
- [ ] A lista de segmentos tem os 20 itens da carga inicial e nenhum de categoria proibida.
