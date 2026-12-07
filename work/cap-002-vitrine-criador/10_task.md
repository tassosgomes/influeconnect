---
status: pending
task_kind: vertical
blocked_by: ["9.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Published Minimum" --minimum-expected-tests 7'
gate_expect: "pelo menos 7 testes de ponta a ponta passam (exit 0); menos que 7 selecionados sai com 9; nenhum sai com 8"
---

# 10.0 A vitrine publicada nunca fica abaixo do mínimo

**Fatia:** V-10 · **Cobre:** RN-42, RN-43, RF-03 e RF-05 (vitrine publicada) · **Spec:** `techspec.md`, seção V-10 · **ADR:** ADR-001

## Comportamento

Com a vitrine publicada, nenhuma ação a deixa incompleta:

- Pausar ou excluir o **último pacote ativo** e remover a **única rede** respondem
  `CREATORS_PUBLISHED_MINIMUM_REQUIRED`, com `missing`, e nada é gravado. A tela explica e oferece "Pausar vitrine",
  que pausa e volta à mesma tela, **sem repetir a ação sozinha**.
- **Exceção:** levar a maior rede para fora da faixa é permitido, porque corrigir o número nunca pode ser impedido. A
  API responde `409 CREATORS_PAUSE_CONFIRMATION_REQUIRED` até vir `confirmPause: true`. Confirmado, o número é salvo, a
  vitrine passa a **Pausada** e `vitrine.rede_alterada.v1` e `vitrine.pausada.v1` são gravados juntos.
- O painel mostra "Pausada" com o motivo, e republicar fora da faixa é recusado.
- Duas pausas simultâneas dos dois últimos pacotes ativos: só uma vence.

A regra fica num ponto só do agregado, chamado por **toda** alteração.

## Fora do escopo desta task

Página pública e busca (CAP-004).

## Decisões fechadas

- RN-42 e RN-43; TD-01 (trava por vitrine).
- O motivo da pausa é derivado de `followersInRange`, e não gravado.

## Modificar / Referenciar

- **modificar:** agregado da vitrine e as telas de redes, pacotes e painel criados nas tasks anteriores
- **ref:** `api-contract.yaml` (`saveShowcaseNetworks` com `confirmPause`)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Último pacote ativo | `design/pacotes-ultimo-ativo.png` (55:1003) | 390px | Publicada com um pacote ativo; pausar |
| Única rede | `design/redes-unica-rede.png` (65:1450) | 390px | Publicada com uma rede; remover |
| Sair da faixa | `design/redes-vai-sair-da-faixa.png` (55:1089), `design/painel-pausada-fora-da-faixa.png` (55:1168) | 390px | Publicada; TikTok com 120.000 |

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Published Minimum" --minimum-expected-tests 7`
- [ ] Um teste de domínio percorre **todas** as alterações do agregado com a vitrine publicada e prova que o mínimo se mantém.
- [ ] Último pacote, única rede, saída da faixa com e sem confirmação e pausas simultâneas têm teste; o `409` não grava nada.
- [ ] Cenário no navegador: os três diálogos, com foco preso e devolvido.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
