---
status: in_progress
task_kind: vertical
blocked_by: ["1.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - MediaKit" --minimum-expected-tests 6'
gate_expect: "pelo menos 6 testes de ponta a ponta passam (exit 0); menos que 6 selecionados sai com 9; nenhum sai com 8"
---

# 7.0 Criador monta o mídia kit

**Fatia:** V-07 · **Cobre:** RF-06, RN-45, RN-46 · **Spec:** `techspec.md`, seção V-07 · **ADR:** ADR-001

## Comportamento

Em `/criador/vitrine/midia-kit`, o criador adiciona até 6 trabalhos e descreve o público, com `saveShowcaseMediaKit`.

- Só são aceitos links `https` de **publicações** do Instagram e do TikTok, nos formatos da V-07, incluindo os links
  curtos do TikTok. Perfil, outro site, domínio parecido (`instagram.com.exemplo.com`), `javascript:`, porta ou
  credencial respondem `CREATORS_WORK_URL_NOT_SUPPORTED`, e a tela dá exemplos.
- A query do link é descartada. A API **não acessa** o link.
- Título com contato responde `CREATORS_CONTACT_INFO_NOT_ALLOWED`. Sétimo trabalho, `400`.
- Público opcional: até 2 faixas etárias, um gênero predominante e até 3 cidades da lista.
- Adicionar, editar, excluir ou mover um trabalho salva na hora. O público é salvo pelo botão.
- "Mover para cima" e "Mover para baixo" mantêm o foco no item e anunciam a nova posição.
- A etapa é opcional: limpar tudo é aceito e não entra em `missing`.

## Fora do escopo desta task

Exibição na prévia (8.0); imagens enviadas no mídia kit (fora da capacidade).

## Decisões fechadas

- TD-07: link curto do TikTok aceito sem resolver o destino.
- A regra de texto sem contato é a da 2.0. Se a 2.0 ainda não estiver na branch, pare: a execução é sequencial.

## Modificar / Referenciar

- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`
- **ref:** `api-contract.yaml` (`saveShowcaseMediaKit`); `techspec.md`, V-07 (formatos de link)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Mídia kit vazio | `design/midia-kit-vazio.png` (65:1344) | 390px | Sem trabalhos nem público |
| Mídia kit | `design/midia-kit.png` (55:425), `design/midia-kit-menu.png` (65:1572) | 390px | Três trabalhos; menu do primeiro |
| Link recusado | `design/midia-kit-link-recusado.png` (55:525) | 390px | Link de um perfil |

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - MediaKit" --minimum-expected-tests 6`
- [ ] Cada formato aceito e cada recusado da V-07 tem um caso de teste; a ordem é preservada.
- [ ] Cenário no navegador: adicionar, reordenar só pelo teclado, link recusado e limpar tudo.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
