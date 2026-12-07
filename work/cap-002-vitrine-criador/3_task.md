---
status: pending
task_kind: vertical
blocked_by: ["1.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Networks" --minimum-expected-tests 8'
gate_expect: "pelo menos 8 testes de ponta a ponta passam (exit 0); menos que 8 selecionados sai com 9; nenhum sai com 8"
---

# 3.0 Criador informa as redes e vê o porte

**Fatia:** V-03 · **Cobre:** RF-03 (rascunho), RN-34, RN-35, RN-36, RN-37, RN-48 · **Spec:** `techspec.md`, seção V-03 · **ADR:** ADR-001

## Comportamento

Em `/criador/vitrine/redes`, o criador informa @ e seguidores do Instagram, do TikTok ou dos dois, com
`saveShowcaseNetworks`. A lista enviada substitui a atual, e lista vazia é aceita em rascunho.

- `@nome`, `nome` e o endereço do perfil colado registram o mesmo @, em minúsculas e sem `@`. Formato inválido
  responde `CREATORS_HANDLE_INVALID`, e rede repetida, `CREATORS_NETWORK_DUPLICATED`.
- O porte vem da **maior** rede, sem somar: 1.000 a 9.999 é nano; 10.000 a 100.000 é micro. 8.000 e 30.000 dão micro.
- Fora de 1.000 a 100.000, o rascunho é salvo, `size` é nulo, `followersInRange` é falso e a tela explica a faixa.
- O mesmo @ em outra vitrine é aceito.
- Mudança de @ ou de seguidores grava `vitrine.rede_alterada.v1`, só com identificadores. Salvar igual não grava nada.
- A tela diz que os números são declarados.

## Fora do escopo desta task

Regras de vitrine publicada: sair da faixa e remover a única rede (10.0). Remover rede com pacotes (5.0).

## Decisões fechadas

- Formatos e normalização do @ da V-03. Nenhuma consulta às redes sociais.
- O evento é registrado no `IntegrationEventRegistry` mesmo sem consumidor.

## Modificar / Referenciar

- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`
- **ref:** `src/InflueConnect.Infra.Persistence/Outbox/`; `api-contract.yaml` (`saveShowcaseNetworks`)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Redes | `design/redes.png` (54:255) | 390px | 8.720 no Instagram e 12.430 no TikTok |
| Fora da faixa, em rascunho | `design/redes-fora-da-faixa.png` (54:321) | 390px | Só Instagram, com 870 |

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Networks" --minimum-expected-tests 8`
- [ ] 999, 1.000, 9.999, 10.000, 100.000 e 100.001 dão o porte e a faixa certos.
- [ ] As três formas do @ registram o mesmo valor; inválido e repetido respondem os `code` do contrato.
- [ ] O evento é gravado só quando algo muda, sem @ nem número no conteúdo.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
