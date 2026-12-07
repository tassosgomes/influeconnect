---
status: pending
task_kind: vertical
blocked_by: ["1.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Positioning" --minimum-expected-tests 7'
gate_expect: "pelo menos 7 testes de ponta a ponta passam (exit 0); menos que 7 selecionados sai com 9; nenhum sai com 8"
---

# 4.0 Criador escolhe cidade-base e nichos

**Fatia:** V-04 · **Cobre:** RF-04, RN-38, RN-39 · **Spec:** `techspec.md`, seção V-04 · **ADR:** ADR-001

## Comportamento

Em `/criador/vitrine/cidade-nichos`, o criador escolhe UF, município e de 1 a 3 nichos, com
`saveShowcasePositioning`.

- `listCreatorNiches` devolve os nichos ativos na ordem definida. A lista inicial tem os 18 da V-04, por migração.
- Um nicho só é automaticamente o principal. Com dois ou três sem principal, `CREATORS_MAIN_NICHE_REQUIRED`. Quarto
  nicho e principal fora da lista respondem `400 CREATORS_VALIDATION_ERROR`, e a tela impede marcar o quarto.
- Nicho desativado é recusado para quem não o tem (`CREATORS_NICHE_NOT_AVAILABLE`) e continua valendo para quem já usa.
- Município inexistente responde `CREATORS_MUNICIPALITY_NOT_FOUND`. Trocar a UF limpa o município na tela.
- A resposta traz cidade e nichos por extenso.

## Fora do escopo desta task

Cidades do público, que são do mídia kit (7.0).

## Decisões fechadas

- Lista e ids de nichos da V-04. Ela muda por migração de dados, sem tela.

## Modificar / Referenciar

- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`
- **ref:** `src/Modules/Creators/InflueConnect.Creators.Infra.Data/Queries/RegionQueries.cs`; `web/src/app/anunciante/perfil/` (UF e município); `api-contract.yaml` (`listCreatorNiches`, `saveShowcasePositioning`)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Cidade e nichos | `design/cidade-nichos.png` (54:378) | 390px | Três nichos, Gastronomia principal |

## Verificações do projeto

Cada comando roda separadamente; registre o exit code de cada um.

| Componente | Comando | Resultado esperado | Fonte |
|---|---|---|---|
| Backend .NET | `dotnet build InflueConnect.slnx --configuration Debug` | exit 0, 0 warnings | `.github/workflows/ci.yml` job backend |
| Backend .NET | `dotnet test InflueConnect.slnx --configuration Debug` | exit 0, suíte completa, incluindo a da CAP-001 sem asserção alterada | `.github/workflows/ci.yml` job backend |
| Backend .NET | `bash scripts/db/check-pending-migrations.sh` | exit 0 | `.github/workflows/ci.yml` job backend |
| Backend .NET | `BASE_REF=origin/main bash scripts/ci/check-migrations-immutable.sh` | exit 0 | `.github/workflows/ci.yml` job backend (PR) |
| Web Next.js | `npm --prefix web ci --ignore-scripts` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run lint` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run typecheck` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run build` | exit 0 | `.github/workflows/ci.yml` job web |

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Positioning" --minimum-expected-tests 7`
- [ ] Os 18 nichos aparecem na ordem; um nicho único vira o principal.
- [ ] Cada recusa responde o `code` do contrato, e nicho inativo já usado continua salvo.
- [ ] Cenário no navegador: limite de três, escolha do principal e troca de UF, também pelo teclado.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
