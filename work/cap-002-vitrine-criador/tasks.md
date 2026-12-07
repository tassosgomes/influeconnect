---
tsg_artifact: tasks
product: influeconnect
capability: CAP-002
version: 1.0
status: approved
updated: 2026-12-06
sources: work/cap-002-vitrine-criador/prd.md@1.0, work/cap-002-vitrine-criador/techspec.md@1.0
---

# Plano de Implementação — CAP-002 Vitrine do criador

> **TechSpec de origem:** [techspec.md](techspec.md) (v1.0, aprovada em 2026-12-06)
> **Escopo:** Full-stack (API `Creators`, Worker, web Next.js)
> **ADRs pertinentes:** [ADR-001](../../docs/adr/adr-001.md), [ADR-003](../../docs/adr/adr-003.md), [ADR-004](../../docs/adr/adr-004.md), [ADR-005](../../docs/adr/adr-005.md)
> **Status do plano:** Confirmado para implementação (2026-12-06)

## Visão Geral

Ao final, um criador sai das boas-vindas, monta a vitrine em etapas pelo celular, vê a prévia e publica. Depois pode
editar, pausar e republicar, e uma vitrine publicada nunca fica incompleta. Cada task é uma fatia da TechSpec, com web
e API juntas.

## Fases

### Fase 1 — Montar (1.0 a 7.0)

Começar, perfil, redes, cidade e nichos, pacotes, foto e mídia kit. Checkpoint: no Compose local, montar a vitrine
inteira pelo navegador, com foto enviada ao MinIO, sair e reencontrar tudo em outro navegador.

### Fase 2 — Publicar (8.0 a 10.0)

Prévia, publicação e proteção do mínimo. Checkpoint: publicar, tentar pausar o último pacote ativo e ser impedido,
atualizar os seguidores para fora da faixa e ver a vitrine pausar depois da confirmação.

## Mapa de Entrega

| Fatia | Task | Comportamento observável | Gate | Bloqueado por |
|---|---|---|---|---|
| V-01 | 1.0 | Criador começa e retoma a vitrine | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Showcase" --minimum-expected-tests 9` | Nenhum |
| V-02 | 2.0 | Criador salva nome público e bio | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Profile" --minimum-expected-tests 6` | 1.0 |
| V-03 | 3.0 | Criador informa as redes e vê o porte | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Networks" --minimum-expected-tests 8` | 1.0 |
| V-04 | 4.0 | Criador escolhe cidade-base e nichos | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Positioning" --minimum-expected-tests 7` | 1.0 |
| V-05 | 5.0 | Criador mantém os pacotes | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Packages" --minimum-expected-tests 12` | 3.0 |
| V-06 | 6.0 | Criador envia e enquadra a foto | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Photo" --minimum-expected-tests 14` | 2.0 |
| V-07 | 7.0 | Criador monta o mídia kit | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - MediaKit" --minimum-expected-tests 6` | 1.0 |
| V-08 | 8.0 | Criador vê a prévia | `npm --prefix web test -- src/app/criador/vitrine/previa/preview.test.ts` | 4.0, 5.0, 6.0, 7.0 |
| V-09 | 9.0 | Criador publica, pausa e republica | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Publishing" --minimum-expected-tests 12` | 8.0 |
| V-10 | 10.0 | A vitrine publicada nunca fica abaixo do mínimo | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Published Minimum" --minimum-expected-tests 7` | 9.0 |

Não há habilitadores. O projeto HTTP compartilhado nasce na 1.0, o script de testes da web na 2.0 e o armazenamento na
6.0, que são as primeiras tasks que precisam deles. A execução é sequencial, na ordem numérica.

## Tasks

- [x] 1.0 Criador começa e retoma a vitrine
- [ ] 2.0 Criador salva nome público e bio
- [ ] 3.0 Criador informa as redes e vê o porte
- [ ] 4.0 Criador escolhe cidade-base e nichos
- [ ] 5.0 Criador mantém os pacotes
- [ ] 6.0 Criador envia e enquadra a foto
- [ ] 7.0 Criador monta o mídia kit
- [ ] 8.0 Criador vê a prévia
- [ ] 9.0 Criador publica, pausa e republica
- [ ] 10.0 A vitrine publicada nunca fica abaixo do mínimo

## Verificação herdada

| Componente | Fonte | Checks e limites | Estado da base | Resolução planejada |
|---|---|---|---|---|
| Backend .NET | `.github/workflows/ci.yml` job backend | build (`TreatWarningsAsErrors`), testes, migrations pendentes e imutabilidade | Verde na `main` (`55342d8`), com 273 testes | — |
| Web | `.github/workflows/ci.yml` job web | `npm ci --ignore-scripts`, lint, typecheck, build | Verde | Não havia testes da web. A 2.0 cria `npm test` com o executor do Node, para lógica pura. A interface é comprovada no navegador, contra as referências visuais |
| Docker e deploy | `.github/workflows/ci.yml` job docker | compose local e de deploy, build das imagens | Verde | A 6.0 altera os dois compose e os placeholders do CI |
| Contrato | `.github/workflows/ci.yml` job "OpenAPI contract lint" | Spectral sem erros | Verde | — |
| Qualidade | SonarCloud (check da PR) | Quality Gate, com no máximo 3% de linhas novas duplicadas | Verde | Evitar blocos repetidos entre etapas e testes: foi o que reprovou a PR #14 |
| Homologação | `DEPLOY_ENABLED` ligado | Todo merge na `main` publica | No ar | **O merge desta capacidade espera o bucket do R2 e as `Storage__*` na homologação** |

## Cobertura

| Requisito | Task(s) |
|---|---|
| RF-01 | 1.0 |
| RF-02 | 2.0, 6.0 |
| RF-03 | 3.0, 10.0 |
| RF-04 | 4.0 |
| RF-05 | 5.0, 10.0 |
| RF-06 | 7.0 |
| RF-07 | 8.0 |
| RF-08 | 9.0 |
| RN-01 | 1.0 |
| RN-07 | 9.0 |
| RN-10 | 1.0, 9.0 |
| RN-30 | 1.0, 8.0 |
| RN-31 | 1.0, 9.0 |
| RN-32 | 1.0, 9.0 |
| RN-33 | 9.0 |
| RN-34 | 3.0 |
| RN-35 | 3.0, 9.0 |
| RN-36 | 3.0 |
| RN-37 | 3.0, 8.0 |
| RN-38 | 4.0 |
| RN-39 | 4.0 |
| RN-40 | 5.0, 8.0 |
| RN-41 | 5.0, 8.0 |
| RN-42 | 10.0 |
| RN-43 | 10.0 |
| RN-44 | 9.0 |
| RN-45 | 2.0, 5.0, 7.0 |
| RN-46 | 7.0 |
| RN-47 | 9.0 |
| RN-48 | 3.0 |

**Categorias transversais:**
- Observabilidade: os contadores da TechSpec nascem com o comportamento, em 1.0, 6.0, 9.0 e 10.0.
- Segurança e LGPD: nenhum texto livre, @ ou URL assinada em logs; foto sem metadados (6.0).
- Migração de dados: nichos, na 4.0.

> Verificado por `validate_plan.py` antes do handoff.
