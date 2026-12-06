---
tsg_artifact: tasks
product: influeconnect
capability: CAP-001
version: 1.1
status: approved
updated: 2026-12-05
sources: work/cap-001-cadastro-acesso/prd.md@1.0, work/cap-001-cadastro-acesso/techspec.md@1.1
---

# Plano de Implementação — CAP-001 Cadastro e acesso

> **TechSpec de origem:** [techspec.md](techspec.md) (v1.1, aprovada em 2026-12-05; ajuste de 2026-12-06)
> **Escopo:** Full-stack (API .NET: `Accounts` e `Creators`; Worker; web Next.js)
> **ADRs pertinentes:** [ADR-001](../../docs/adr/adr-001.md), [ADR-002](../../docs/adr/adr-002.md), [ADR-003](../../docs/adr/adr-003.md)
> **Status do plano:** Confirmado para implementação (2026-12-05)

## Visão Geral

Ao final, anunciantes e criadores conseguem:
- criar conta por e-mail e senha ou pelo Google;
- confirmar o e-mail, entrar, sair e recuperar a senha;
- aceitar novas versões dos termos;
- no caso do anunciante, definir segmento e região alvo.

O administrador entra com segundo fator e suspende ou reativa contas, com efeito imediato. Cada
task é uma fatia da TechSpec que atravessa web e API, com teste de ponta a ponta próprio.

## Fases

### Fase 1 — Entrada na plataforma (1.0 → 2.0)

Cadastro, confirmação e sessão. Checkpoint: em `docker compose up`, cadastrar em
`http://localhost:3000/cadastro`, confirmar pelo link gravado em `.mail-outbox/`, entrar, recarregar
depois de 15 minutos continuando logado e sair.

### Fase 2 — Jornadas da pessoa usuária (3.0, 4.0, 5.0, 6.0)

Recuperação de senha, perfil do anunciante, Google e nova versão dos termos. As quatro dependem só
de 2.0 e têm arquivos quase disjuntos, então podem andar em qualquer ordem. Checkpoint: cada jornada
manual da sua task.

### Fase 3 — Administração (7.0 → 8.0)

Admin provisionado, 2FA e gestão de contas. Checkpoint: provisionar um admin, definir a senha,
configurar o autenticador, entrar, suspender uma conta de teste e ver essa conta perder o acesso na
hora.

## Mapa de Entrega

| Fatia | Task | Comportamento observável | Gate | Bloqueado por |
|---|---|---|---|---|
| V-01 | 1.0 | Cadastro por e-mail com confirmação; resposta igual para e-mail existente | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Register" --minimum-expected-tests 9` | Nenhum |
| V-02 | 2.0 | Entrar, renovar, sair; reenvio da confirmação; bloqueio por tentativas; gate de conta suspensa | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Session" --minimum-expected-tests 12` | 1.0 |
| V-03 | 3.0 | Recuperação de senha que encerra as outras sessões | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - PasswordReset" --minimum-expected-tests 6` | 2.0 |
| V-04 | 4.0 | Perfil do anunciante com segmento e região (regiões do `Creators`) | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdvertiserProfile" --minimum-expected-tests 10` | 2.0 |
| V-05 | 5.0 | Cadastro e entrada com Google, ligando a conta existente | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Google" --minimum-expected-tests 7` | 2.0 |
| V-06 | 6.0 | Nova versão dos termos bloqueia até o aceite | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - Terms" --minimum-expected-tests 6` | 2.0 |
| V-07 | 7.0 | Admin provisionado entra só com 2FA | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdminMfa" --minimum-expected-tests 8` | 3.0 |
| V-08 | 8.0 | Consulta, suspensão imediata e reativação de contas | `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Accounts - AdminAccounts" --minimum-expected-tests 9` | 7.0 |

Não há habilitadores. O projeto `tests/InflueConnect.EndToEndTests`, a remoção dos relaxamentos dos
testes de arquitetura e o prefixo de `code` por módulo nascem dentro da 1.0, que é a primeira fatia
que precisa deles.

A sintaxe do seletor foi conferida em 2026-12-05 no projeto real: `--filter-trait` com
`--minimum-expected-tests` seleciona os testes, e um filtro sem testes sai com código 8.

**Ajuste aprovado em 2026-12-06:** o reenvio da confirmação de e-mail saiu da 1.0 e foi para a 2.0.
O contrato exige sessão para `resendEmailConfirmation`, e o login só nasce na 2.0 (bloqueio
levantado pelo implementer no preflight da 1.0, run `run.RxJRrJhK`). O contrato não mudou.

## Tasks

- [x] 1.0 Cadastro por e-mail e senha com confirmação
- [x] 2.0 Entrar, sair e manter a sessão na web
- [x] 3.0 Recuperação de senha
- [x] 4.0 Perfil do anunciante com segmento e região alvo
- [x] 5.0 Cadastro e entrada com Google
- [ ] 6.0 Aceite de nova versão dos termos
- [ ] 7.0 Acesso do administrador com segundo fator
- [ ] 8.0 Gestão de contas pelo administrador

## Verificação herdada

| Componente | Fonte | Checks e limites | Estado da base | Resolução planejada |
|---|---|---|---|---|
| Backend .NET | `.github/workflows/ci.yml`, job `backend` | `dotnet tool restore`; `dotnet restore`; `dotnet build` (Debug, `TreatWarningsAsErrors`, `BannedSymbols`, pacotes banidos); `dotnet test` (Architecture, Unit, Integration); `scripts/db/check-pending-migrations.sh`; `scripts/ci/check-migrations-immutable.sh` (em PR). Sem limite de cobertura configurado | Verde na `main` (a1647ee): build sem avisos e 138/138 testes, verificados de forma independente em 2026-12-05, e PR #4 com todos os checks verdes | Três regras de arquitetura relaxadas na Fase 0: a 1.0 as endurece |
| Web Next.js | `.github/workflows/ci.yml`, job `web` | `npm ci --ignore-scripts`; `npm run lint`; `npm run typecheck`; `npm run build` | Verde na PR #4 | **Lacuna:** não há runner de testes da web. A UI de cada fatia é comprovada por cenário manual e pelos checks estáticos. Incluir testes de UI (por exemplo, Playwright) é decisão de projeto, fora deste plano |
| Docker | `.github/workflows/ci.yml`, job `docker` | `docker compose config --quiet`; build das imagens de api, worker e web | Verde na PR #4 | — |
| Contrato | `contracts.md` (Spectral 6.17.1) | Lint do `api-contract.yaml` com o ruleset do repositório, sem erros | 0 erros, 1 aviso aceito | A 1.0 adiciona o job de lint de contrato ao CI |
| Qualidade | SonarCloud (check da PR) | Quality Gate (nota de segurança A no código novo) | Verde na PR #4 depois das correções | Cada PR da CAP-001 precisa passar no Quality Gate |

## Cobertura

| Requisito | Task(s) |
|---|---|
| RF-01 | 1.0 |
| RF-02 | 1.0, 2.0 |
| RF-03 | 5.0 |
| RF-04 | 4.0 |
| RF-05 | 2.0 |
| RF-06 | 3.0 |
| RF-07 | 6.0 |
| RF-08 | 7.0 |
| RF-09 | 8.0 |
| RN-01 | 1.0, 5.0, 7.0 |
| RN-02 | 1.0, 5.0 |
| RN-03 | 1.0, 5.0, 6.0 |
| RN-04 | 6.0 |
| RN-05 | 1.0, 5.0 |
| RN-06 | 1.0, 5.0 |
| RN-07 | 2.0 |
| RN-08 | 1.0, 2.0, 3.0 |
| RN-09 | 7.0 |
| RN-10 | 2.0, 8.0 |
| RN-11 | 8.0 |
| RN-12 | 4.0 |
| RN-13 | 4.0 |
| RN-14 | 4.0 |
| RN-15 | 1.0, 2.0, 3.0 |

**RN-07** (ações de valor exigem e-mail confirmado): a 2.0 entrega o estado de confirmação na
fachada pública do `Accounts`. A recusa com `ACCOUNTS_EMAIL_NOT_CONFIRMED` é aplicada pelas
capacidades donas das ações (CAP-002, CAP-005, CAP-006).

**Categorias transversais:**
- Observabilidade: contadores de negócio e remoção da query `token`, nas tasks 1.0 e 2.0.
- Segurança: segredos por ambiente e nenhum dado pessoal no outbox, distribuídos por fatia.
- Migração de dados: termos e segmentos na 1.0 e na 4.0; IBGE na 4.0.

> Verificado por `validate_plan.py` antes do handoff.
