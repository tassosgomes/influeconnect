---
tsg_artifact: contract
product: influeconnect
capability: CAP-001
version: 1.0
status: approved
updated: 2026-12-06
sources: work/cap-001-endurecimento/prd.md@1.0
---

# Contratos de integração — CAP-001 endurecimento

> PRD: `work/cap-001-endurecimento/prd.md` (v1.0)
> Data: 2026-12-06
> Estado do conjunto: **Não aplicável: sem mudança de contrato**

## Seleção e escopo

Esta entrega não cria nem altera nenhuma interface. A implementação passa a cumprir o contrato que
já existe, [`../cap-001-cadastro-acesso/api-contract.yaml`](../cap-001-cadastro-acesso/api-contract.yaml)
versão 1.0.1, aprovado no PRD original:

| Requisito | Operação e resposta já previstas no contrato 1.0.1 |
|---|---|
| RF-10, RF-11 | `429 ACCOUNTS_TOO_MANY_ATTEMPTS` com `Retry-After` nas operações públicas |
| RF-12 | `401 ACCOUNTS_UNAUTHENTICATED` para token de acesso inválido |
| RF-13 | `verifyMfa` → `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED` |
| RF-14 | `login` → `429 ACCOUNTS_TOO_MANY_ATTEMPTS` com `Retry-After` |
| RF-15 | `googleLogin` → `403 ACCOUNTS_ACCOUNT_SUSPENDED` |
| RF-18 | `getAccountAdmin` → `404 ACCOUNTS_NOT_FOUND` em `application/problem+json` |

- **AsyncAPI:** não aplicável, porque os eventos continuam internos.
- **ODCS:** não aplicável.

## Validação

Sem documento técnico novo. O lint do contrato 1.0.1 continua no CI (job "OpenAPI contract lint").
A conformidade das respostas acima é verificada pelos testes de ponta a ponta das tasks.
