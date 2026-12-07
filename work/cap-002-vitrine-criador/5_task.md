---
status: in_progress
task_kind: vertical
blocked_by: ["3.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Packages" --minimum-expected-tests 12'
gate_expect: "pelo menos 12 testes de ponta a ponta passam (exit 0); menos que 12 selecionados sai com 9; nenhum sai com 8"
---

# 5.0 Criador mantém os pacotes

**Fatia:** V-05 · **Cobre:** RF-05 (rascunho), RN-40, RN-41, RN-45 · **Spec:** `techspec.md`, seção V-05 · **ADR:** ADR-001

## Comportamento

Em `/criador/vitrine/pacotes`, o criador cria, edita, pausa, reativa e exclui pacotes.

- Criar com título, rede vinculada, descrição e preço maior que zero deixa o pacote **Ativo**. Sem preço ou com zero,
  `400 CREATORS_VALIDATION_ERROR`.
- Rede não vinculada responde `CREATORS_PACKAGE_NETWORK_NOT_LINKED`. Contato no texto responde
  `CREATORS_CONTACT_INFO_NOT_ALLOWED`, pela mesma regra da 2.0.
- O décimo primeiro pacote, contando pausados, responde `CREATORS_PACKAGE_LIMIT_REACHED`, **inclusive em duas
  criações simultâneas**.
- Pausar e reativar são idempotentes. Excluir pede confirmação e é definitivo.
- Pacote de outra conta responde igual a inexistente: `404 CREATORS_PACKAGE_NOT_FOUND`.
- Remover em Redes uma rede com pacotes, ativos ou pausados, responde `CREATORS_NETWORK_IN_USE`, e a tela nomeia os
  pacotes.
- O campo de preço aceita `150`, `150,00` e `R$ 1.500,00` e envia centavos. A exibição omite os centavos zerados e diz
  que o valor é de referência.
- A criação mostra o lembrete de identificar a publicidade (#publi).

## Fora do escopo desta task

Proteção do último pacote ativo numa vitrine publicada (10.0).

## Decisões fechadas

- O limite é garantido sob a trava da vitrine (TD-01).
- Exclusão física: nada referencia pacotes ainda.

## Modificar / Referenciar

- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`
- **modificar:** `web/src/app/accounts-api.ts` (método `DELETE`) e a etapa de redes da 3.0 (rede em uso)
- **ref:** `api-contract.yaml` (`createPackage`, `updatePackage`, `pausePackage`, `reactivatePackage`, `deletePackage`)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Sem pacotes | `design/pacotes-vazio.png` (65:1324) | 390px | Vitrine sem pacote |
| Lista | `design/pacotes.png` (54:469) | 390px | Dois ativos e um pausado |
| Novo pacote, erro de preço | `design/pacote-novo.png` (54:545) | 390px | Preço zero |
| Menu e exclusão | `design/pacotes-menu.png` (55:1739), `design/pacotes-excluir.png` (55:1832) | 390px | "Mais ações"; depois Excluir |
| Rede com pacotes | `design/redes-rede-com-pacotes.png` (65:1524) | 390px | Remover o TikTok com um pacote ligado |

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
| Web Next.js | `npm --prefix web test` | exit 0 (script criado na 2.0) | `.github/workflows/ci.yml` job web |

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Packages" --minimum-expected-tests 12`
- [ ] Cada operação e cada `code` acima têm teste; duas criações simultâneas não passam de 10.
- [ ] A conversão de preço tem teste na web para os formatos aceitos e os inválidos.
- [ ] Cenário no navegador: menu "Mais ações", exclusão com foco devolvido ao gatilho e rede em uso.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
