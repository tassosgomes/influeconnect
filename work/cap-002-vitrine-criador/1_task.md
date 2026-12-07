---
status: pending
task_kind: vertical
blocked_by: []
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Showcase" --minimum-expected-tests 9'
gate_expect: "pelo menos 9 testes de ponta a ponta passam (exit 0); menos que 9 selecionados sai com 9; nenhum sai com 8"
---

# 1.0 Criador começa e retoma a vitrine

**Fatia:** V-01 · **Cobre:** RF-01, RN-01, RN-30, RN-31 · **Spec:** `techspec.md`, seção V-01 · **ADR:** ADR-001, ADR-003

## Comportamento

Um criador sem vitrine escolhe montar a dele em `/criador/boas-vindas`. A web chama `startShowcase` e leva ao
painel `/criador/vitrine`, que mostra a situação, as cinco etapas, o que falta e a próxima ação.

- `startShowcase` responde `201` com o rascunho, todos os campos do contrato vazios e `missing` completo.
- Com vitrine existente, responde `409 CREATORS_SHOWCASE_ALREADY_EXISTS`, inclusive em dois toques simultâneos. A
  web trata como "já começou" e segue para o painel.
- `getMyShowcase` sem vitrine responde `404 CREATORS_SHOWCASE_NOT_FOUND`, e o painel redireciona às boas-vindas. Com
  vitrine, as boas-vindas redirecionam ao painel.
- Sem sessão, `401 CREATORS_UNAUTHENTICATED`. Anunciante e admin, `403 CREATORS_FORBIDDEN`. Conta suspensa e termos
  pendentes continuam respondendo os `ACCOUNTS_*` do gate.
- A vitrine é sempre a da conta do token. Nenhuma rota recebe ou devolve a vitrine de outra conta.
- Quem sai e entra em outro aparelho reencontra o painel como estava.

Entra também a base que todas as tasks usam: a conversão de `Result` em erro e a leitura da conta passam para um
projeto compartilhado **sem mudar o comportamento da CAP-001** (TD-02), e o erro passa a levar `errors` e `missing`
(TD-04). As páginas `/criador/*` respondem `Cache-Control: private, no-store`.

## Fora do escopo desta task

Gravar qualquer etapa (2.0 a 7.0), prévia (8.0) e publicar (9.0). As etapas do painel levam a páginas que nascem nas próprias tasks; até lá, o item aparece sem link.

## Decisões fechadas

- TD-01, TD-02 e TD-04 de `techspec.md`.
- As telas seguem o `DESIGN.md`. Só os tokens globais necessários são corrigidos, sem quebrar as telas da CAP-001.
- RN-47: a suspensão não altera a vitrine, e os eventos de suspensão não são consumidos (TD-03).

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Api/Extensions/ModulesExtensions.cs` (policy de criador)
- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`
- **modificar:** `src/Modules/Accounts/InflueConnect.Accounts.Api/ApiModels/Responses/ResultExtensions.cs` e `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/AccountSubject.cs` (mudam de projeto)
- **modificar:** `src/InflueConnect.SharedKernel/Results/Error.cs`, `tests/InflueConnect.ArchitectureTests/ProjectArchitecture.cs`, `InflueConnect.slnx`
- **modificar:** `web/src/app/accounts-api.ts`, `web/src/app/account-area.tsx`, `web/src/app/criador/boas-vindas/page.tsx`, `web/src/app/globals.css`, `web/next.config.ts`
- **ref:** `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/SaveAdvertiserProfile/` (trava, validação e `Result`)
- **ref:** `api-contract.yaml` (`startShowcase`, `getMyShowcase`); `.claude/skills/dotnet/`; `DESIGN.md`

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Boas-vindas | `design/boas-vindas.png` (65:1303) | 390px | Criador sem vitrine em `/criador/boas-vindas` |
| Painel, rascunho | `design/painel-rascunho.png` (54:44) | 390px | Perfil e redes prontos |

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Showcase" --minimum-expected-tests 9`
- [ ] `201`, `409`, `404`, `401` e `403` respondem os `code` do contrato, e duas criações simultâneas deixam uma vitrine só.
- [ ] A vitrine de uma conta nunca aparece para outra.
- [ ] A suíte da CAP-001 passa sem asserção alterada.
- [ ] Cenário no navegador: começar, sair, entrar em outro navegador e reencontrar o painel.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
