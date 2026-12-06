---
tsg_artifact: tasks
product: influeconnect
capability: CAP-001
version: 1.0
status: approved
updated: 2026-12-06
sources: work/cap-001-endurecimento/prd.md@1.0, work/cap-001-endurecimento/techspec.md@1.0
---

# Plano de Implementação — CAP-001 endurecimento

> **TechSpec de origem:** [techspec.md](techspec.md) (v1.0, aprovada em 2026-12-06)
> **Escopo:** Full-stack (API, Worker, web, proxy)
> **ADRs pertinentes:** [ADR-003](../../docs/adr/adr-003.md), [ADR-004](../../docs/adr/adr-004.md)
> **Status do plano:** Confirmado para implementação (2026-12-06)

## Visão Geral

Ao final, o limite de tentativas distingue as pessoas pela origem real. Trocar a senha ou suspender a
conta corta todo acesso na hora, e o 2FA do administrador resiste a tentativas espalhadas entre
desafios. O envio de e-mail não trava o Worker, a sessão da web não quebra com cookie inválido e a
plataforma publica o canal do titular.

## Fases

### Fase única — endurecimento (1.0 a 4.0)

As quatro fatias são independentes entre si e rodam em sequência, uma delegação por vez.
Checkpoint: a suíte completa verde e cada cenário de "Pronto quando" comprovado.

## Mapa de Entrega

| Fatia | Task | Comportamento observável | Gate | Bloqueado por |
|---|---|---|---|---|
| H-1 | 1.0 | Limite pela origem real, antes do gate de conta | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Hardening Origin" --minimum-expected-tests 3` | Nenhum |
| H-2 | 2.0 | Fim de acesso e 2FA por conta | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Hardening Access" --minimum-expected-tests 6` | Nenhum |
| H-3 | 3.0 | Resend resiliente, cookie robusto, 404 consistente | `dotnet test --project tests/InflueConnect.IntegrationTests --filter-trait "Integration=Accounts - Hardening Robustness" --minimum-expected-tests 2` | Nenhum |
| H-4 | 4.0 | Canal do titular e privacidade dos registros | `dotnet test --project tests/InflueConnect.IntegrationTests --filter-trait "Integration=Observability - Privacy" --minimum-expected-tests 2` | Nenhum |

## Tasks

- [x] 1.0 Limite pela origem real, antes da checagem de conta
- [x] 2.0 Fim de acesso e segundo fator contado por conta
- [ ] 3.0 Robustez de e-mail, sessão web e administração
- [x] 4.0 Canal do titular e privacidade dos registros

## Verificação herdada

| Componente | Fonte | Checks e limites | Estado da base | Resolução planejada |
|---|---|---|---|---|
| Backend .NET | `.github/workflows/ci.yml` job backend | build (`TreatWarningsAsErrors`), testes, migrations pendentes, imutabilidade | Verde na `main` (PRs #10 e #11) | — |
| Web | job web | `npm ci --ignore-scripts`, lint, typecheck, build | Verde | Sem runner de testes da web: UI comprovada por cenário manual |
| Docker e deploy | job docker | `compose config` local e de deploy, build das imagens | Verde | A 1.0 altera os compose: o check de deploy entra na task |
| Contrato | job "OpenAPI contract lint" | Spectral sem erros | Verde | Sem mudança de contrato |
| Qualidade | SonarCloud | Quality Gate | Verde | — |

## Cobertura

| Requisito | Task(s) |
|---|---|
| RF-10 | 1.0 |
| RF-11 | 1.0 |
| RF-12 | 2.0 |
| RF-13 | 2.0 |
| RF-14 | 2.0 |
| RF-15 | 2.0 |
| RF-16 | 3.0 |
| RF-17 | 3.0 |
| RF-18 | 3.0 |
| RF-19 | 4.0 |
| RN-16 | 1.0 |
| RN-17 | 2.0 |
| RN-18 | 2.0 |
| RN-19 | 2.0 |
| RN-20 | 2.0 |
| RN-21 | 1.0 |
| RN-22 | 4.0 |
