---
tsg_artifact: contract
product: influeconnect
capability: CAP-001
version: 1.1
status: approved
updated: 2026-12-05
sources: work/cap-001-cadastro-acesso/prd.md@1.0
---

# Contratos de integração — CAP-001 Cadastro e acesso

> PRD: `work/cap-001-cadastro-acesso/prd.md` (v1.0)
> Data: 2026-12-05
> Estado do conjunto: **Aprovado para implementação** (2026-12-05)

Este conjunto registra o acordo para esta implementação. PRDs posteriores podem evoluí-lo. Ele não
afirma qual contrato está em produção.

## Seleção e escopo

- **HTTP (OpenAPI): aplicável.** A web (Next.js) e, depois, o mobile (MAUI) consomem a API para
  cadastro, acesso, termos, perfil do anunciante e administração.
- **Mensageria (AsyncAPI): não aplicável nesta entrega.** Os eventos `contas.*` do PRD são eventos
  de integração **internos ao monólito**, entregues por outbox no Postgres pelo Worker, sem broker
  externo (baseline, ADR-001). Eles não atravessam uma fronteira de aplicação. O formato deles é
  contrato público do módulo `Accounts` e fica na TechSpec. Se um módulo for extraído (critério de
  extração do baseline), o evento que cruzar a nova fronteira ganha AsyncAPI.
- **Dados (ODCS): não aplicável.** Nenhum dado é disponibilizado a consumidores fora da aplicação.
- **Webhooks:** nenhum nesta entrega.

| Documento | Modalidade/versão do padrão | Versão do contrato | Escopo | Status |
|---|---|---|---|---|
| [api-contract.yaml](api-contract.yaml) | OpenAPI 3.1.0 | 1.0.1 | Recorte da CAP-001: módulo `Accounts` + listas de regiões (dono conceitual: `Creators`) | Aprovado · lint sem erros |
| [api-contract.md](api-contract.md) | Derivado do YAML | 1.0.1 | Igual ao YAML | Aprovado |

## Participantes e interfaces

| Identificador técnico | Provedor | Consumidores conhecidos | Comportamento | Requisitos |
|---|---|---|---|---|
| `registerAccount`, `confirmEmail`, `resendEmailConfirmation` | API · `Accounts` | Web; mobile (futuro) | Cadastro por e-mail com confirmação | RF-01, RF-02, RN-01–RN-03, RN-05, RN-06, RN-15 |
| `googleLogin` | API · `Accounts` | Web; mobile | Entrar ou cadastrar com Google, ligando à conta existente | RF-03, DP-02 |
| `login`, `enrollMfa`, `verifyMfa`, `refreshSession`, `logout` | API · `Accounts` | Web; mobile | Sessão, segundo fator do administrador, renovação e saída | RF-05, RF-08, RN-08, RN-09, RN-15 |
| `requestPasswordReset`, `resetPassword` | API · `Accounts` | Web; mobile | Recuperação de senha | RF-06, RN-15 |
| `getCurrentAccount`, `acceptTerms`, `getCurrentTerms` | API · `Accounts` | Web; mobile | Conta atual e aceite de nova versão | RF-07, RN-03, RN-04, RN-07 |
| `saveAdvertiserProfile`, `listAdvertiserSegments` | API · `Accounts` | Web | Segmento e região alvo do anunciante | RF-04, RN-12–RN-14 |
| `listStates`, `listMunicipalities` | API · `Creators` | Web; e depois CAP-002 e CAP-004 | Lista padronizada de regiões | RN-14 |
| `listAccountsAdmin`, `getAccountAdmin`, `suspendAccount`, `reactivateAccount` | API · `Accounts` | Web (área admin) | Gestão de contas com histórico | RF-09, RN-10, RN-11 |

## Origem e decisões

| Entrada consultada | Versão | Decisão herdada ou nova | Motivo |
|---|---|---|---|
| `work/cap-001-cadastro-acesso/prd.md` | 1.0 | Herdadas: todas as regras RN-01 a RN-15 e DP-01 a DP-06 | Fonte do comportamento |
| `docs/product/architecture-baseline.md` | 1.0 | Herdadas: `/api/v1`, problem+json com `code` por módulo, sem envelope em recurso único, paths em inglês, eventos internos via outbox | Padrões de comunicação |
| `docs/adr/adr-003.md` | Accepted | Herdadas: API como autoridade, Google, 2FA do admin, cookie na web e token no mobile | Identidade |
| Este contrato | — | **Nova:** Google por ID token enviado pelo cliente (`/auth/google-login`) | Mesmo fluxo para web e MAUI; evita redirecionamento pela API |
| Este contrato | — | **Nova:** login como ação (`POST /auth/login`) com resultado `session` ou `mfaChallenge` | Uma porta só para todos os papéis; o segundo fator fica explícito |
| Este contrato | — | **Nova:** cadastro e recuperação respondem `202` sem corpo | Cumpre RN-15 sem `201`/`Location`, que revelariam a criação |
| Este contrato | — | **Nova:** bloqueio por tentativas contado por e-mail enviado, exista ou não a conta | Não revelar existência pelo `429` (RN-15) |

## Evolução e compatibilidade

**1.0.1 (2026-12-05):** emenda aprovada durante a TechSpec. As consultas de regiões são do módulo
`Creators`, então seus erros usam o prefixo `CREATORS_` (`CREATORS_STATE_NOT_FOUND`,
`CREATORS_INTERNAL_ERROR`). O padrão de `Problem.code` passa a ser `^(ACCOUNTS|CREATORS)_[A-Z_]+$`.
A mudança alinha o contrato à regra do baseline (prefixo pelo módulo). Não quebra ninguém: ainda
não há consumidor implementado.

**1.0.0:**

Primeira versão. Não há contrato anterior nem consumidores existentes. As capacidades seguintes
(CAP-002, CAP-005, CAP-006) vão **consumir** `ACCOUNTS_EMAIL_NOT_CONFIRMED` e o estado de conta
suspensa. Mudanças nesses códigos passam a ser incompatíveis assim que elas existirem.

## Validação e verificação

| Documento | Comando e versão da ferramenta | Ruleset | Resultado |
|---|---|---|---|
| [api-contract.yaml](api-contract.yaml) | `npx @stoplight/spectral-cli lint work/cap-001-cadastro-acesso/api-contract.yaml --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` (Spectral 6.17.1) | `rulesets/openapi.yaml` (spectral:oas + regras TSG) | Executado em 2026-12-05 (1.0.0 e de novo na 1.0.1): **0 erros, 1 aviso** |

**Aviso aceito:** `tsg-collection-pagination-params` em `GET /regions/states/{stateCode}/municipalities`.
É coleção com teto fixo (`maxItems: 900`; o maior estado tem menos de 900 municípios), uma exceção
legítima pelas http-conventions §7. O mesmo vale para `/advertiser-segments` (`maxItems: 200`) e
`/regions/states` (`maxItems: 27`).

**Cenários de verificação da implementação** (detalhados na TechSpec):
- cada operação responde os status e `code` documentados;
- cadastro, login e recuperação respondem igual para e-mail com e sem conta;
- o administrador não obtém sessão sem `verifyMfa`;
- conta suspensa recebe `ACCOUNTS_ACCOUNT_SUSPENDED` no login, no Google e na renovação;
- termos desatualizados bloqueiam operações autenticadas, exceto as três liberadas;
- o token de renovação reutilizado é recusado.

## Pendências e handoff

Nenhuma pendência. Conjunto aprovado em 2026-12-05. Próximo passo: `tsg-flow-techspec-creator` com este `contracts.md` e o
`api-contract.yaml`. A TechSpec também define o formato dos eventos internos `contas.*`.
