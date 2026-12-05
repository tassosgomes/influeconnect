# API Contract — CAP-001 Cadastro e acesso

> **Gerado a partir de:** `work/cap-001-cadastro-acesso/prd.md` (v1.0) e `api-contract.yaml`
> **Data:** 2026-12-05
> **Status:** Aprovado
> **Versão do contrato:** 1.0.1

Este documento deriva do YAML, que é a fonte de verdade dos schemas, e descreve o acordo para a
implementação deste PRD. PRDs posteriores podem evoluí-lo.

---

## Premissas e Decisões

| Decisão | Escolha | Motivo |
|---|---|---|
| Autoridade de identidade | A API emite token de acesso (Bearer, curto) e token de renovação (opaco, rotacionado) | ADR-003. A web guarda os tokens no servidor do Next.js (cookie HttpOnly); o mobile, no armazenamento seguro |
| Login com Google | O cliente obtém o **ID token** do Google e o envia para `POST /auth/google-login` | Funciona igual na web e no MAUI, sem redirecionamento OAuth passando pela API |
| Segundo fator do administrador | O login devolve um desafio (`type: mfaChallenge`); a sessão só sai em `/auth/mfa/verify` (TOTP) | RF-08, RN-09 |
| Não revelar e-mail cadastrado | Cadastro e recuperação respondem `202` sem corpo; login responde a mesma credencial inválida | RN-15 |
| Termos desatualizados | `403 ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED` em toda operação autenticada, exceto `GET /accounts/me`, aceite e logout | RF-07, RN-04 |
| Erros | `application/problem+json` com `code` prefixado pelo módulo: `ACCOUNTS_` ou `CREATORS_` (regiões) | Baseline |
| Paginação | `_page` / `_size` só em `/admin/accounts`. As listas de referência têm teto fixo e dispensam paginação | http-conventions §7 |
| Versionamento | `servers: /api/v1` | Baseline |
| Datas | ISO 8601 UTC | Baseline |

---

## Resumo de Endpoints

| Método | Path | Descrição | Auth | Status |
|---|---|---|---|---|
| `POST` | `/accounts` | Cadastrar por e-mail e senha | — | 202, 400, 422, 429, 500 |
| `POST` | `/accounts/email-confirmations` | Confirmar e-mail | — | 204, 400, 422, 500 |
| `GET` | `/accounts/me` | Conta atual | Bearer | 200, 401, 403, 500 |
| `POST` | `/accounts/me/email-confirmation-requests` | Reenviar confirmação | Bearer | 202, 401, 403, 429, 500 |
| `POST` | `/accounts/me/terms-acceptances` | Aceitar termos vigentes | Bearer | 204, 400, 401, 403, 422, 500 |
| `PUT` | `/accounts/me/advertiser-profile` | Salvar perfil do anunciante | Bearer | 200, 400, 401, 403, 422, 500 |
| `POST` | `/auth/login` | Entrar com e-mail e senha | — | 200, 400, 401, 403, 429, 500 |
| `POST` | `/auth/google-login` | Entrar ou cadastrar com Google | — | 200, 400, 401, 403, 422, 500 |
| `POST` | `/auth/mfa/enroll` | Configurar segundo fator | — | 200, 400, 422, 500 |
| `POST` | `/auth/mfa/verify` | Verificar código do segundo fator | — | 200, 400, 401, 422, 429, 500 |
| `POST` | `/auth/refresh` | Renovar sessão | — | 200, 400, 401, 403, 500 |
| `POST` | `/auth/logout` | Sair | Bearer | 204, 400, 401, 500 |
| `POST` | `/auth/password-reset-requests` | Pedir recuperação de senha | — | 202, 400, 429, 500 |
| `POST` | `/auth/password-resets` | Redefinir senha | — | 204, 400, 422, 500 |
| `GET` | `/terms/current` | Termos vigentes | — | 200, 500 |
| `GET` | `/advertiser-segments` | Segmentos do anunciante | — | 200, 500 |
| `GET` | `/regions/states` | UFs | — | 200, 500 |
| `GET` | `/regions/states/{stateCode}/municipalities` | Municípios da UF | — | 200, 404, 500 |
| `GET` | `/admin/accounts` | Consultar contas | Bearer (admin) | 200, 400, 401, 403, 500 |
| `GET` | `/admin/accounts/{accountId}` | Detalhar conta | Bearer (admin) | 200, 401, 403, 404, 500 |
| `POST` | `/admin/accounts/{accountId}/suspend` | Suspender conta | Bearer (admin) | 200, 400, 401, 403, 404, 422, 500 |
| `POST` | `/admin/accounts/{accountId}/reactivate` | Reativar conta | Bearer (admin) | 200, 400, 401, 403, 404, 422, 500 |

---

## Fluxos

**Cadastro por e-mail:**
1. `GET /terms/current` para obter a versão vigente.
2. `POST /accounts`, que responde `202`.
3. A pessoa abre o link de confirmação, e o cliente chama `POST /accounts/email-confirmations`.
4. `POST /auth/login`.
5. Se for anunciante, `PUT /accounts/me/advertiser-profile`.

**Google:**
1. `POST /auth/google-login` com `idToken`.
2. Se a resposta for `422 ACCOUNTS_GOOGLE_SIGNUP_REQUIRED`, o cliente coleta papel, maioridade e
   aceite.
3. O cliente repete a chamada com `signup`.
4. A resposta traz a sessão.

**Administrador:**
1. `POST /auth/login` devolve `mfaChallenge`.
2. Se `enrollmentRequired` for verdadeiro, `POST /auth/mfa/enroll` devolve a URI para o aplicativo
   autenticador.
3. `POST /auth/mfa/verify` com o código devolve a sessão.

**Nova versão dos termos:**
1. Qualquer chamada autenticada devolve `403 ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED`.
2. `GET /accounts/me` mostra `terms.upToDate: false`.
3. O cliente exibe `GET /terms/current`.
4. `POST /accounts/me/terms-acceptances`.

---

## Exemplos principais

### `POST /auth/login` — resposta 200 (anunciante ou criador)

```json
{
  "type": "session",
  "session": {
    "tokenType": "Bearer",
    "accessToken": "eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIwMTkzYTViMiJ9.sig",
    "accessTokenExpiresAt": "2026-12-05T14:00:00Z",
    "refreshToken": "rt_5c1d9e2f7a3b48c6b0d4e8f1a2c3b4d5",
    "refreshTokenExpiresAt": "2027-01-04T13:45:00Z"
  }
}
```

### `POST /auth/login` — resposta 200 (administrador)

```json
{
  "type": "mfaChallenge",
  "mfaChallenge": {
    "challengeToken": "mfa_9a8b7c6d5e4f43a2b1c0d9e8f7a6b5c4",
    "enrollmentRequired": false,
    "expiresAt": "2026-12-05T13:50:00Z"
  }
}
```

### `GET /accounts/me` — resposta 200

```json
{
  "id": "0193a5b2-7c1e-7d40-9a3f-2b6c8e4d1a90",
  "role": "advertiser",
  "name": "Padaria Pão da Tijuca",
  "email": "contato@paodatijuca.com.br",
  "emailConfirmed": true,
  "loginMethods": ["password", "google"],
  "terms": {
    "acceptedVersion": "2026-12-01",
    "acceptedAt": "2026-12-05T13:42:10Z",
    "currentVersion": "2026-12-01",
    "upToDate": true
  },
  "advertiserProfile": {
    "segment": { "id": "food-bakery", "name": "Padarias e confeitarias" },
    "targetRegion": {
      "scope": "municipality",
      "stateCode": "RJ",
      "municipalityCode": "3304557",
      "label": "Rio de Janeiro - RJ"
    }
  },
  "createdAt": "2026-12-05T13:42:10Z"
}
```

### `PUT /accounts/me/advertiser-profile` — request

```json
{
  "segmentId": "food-bakery",
  "targetRegion": { "scope": "municipality", "stateCode": "RJ", "municipalityCode": "3304557" }
}
```

### `POST /admin/accounts/{accountId}/suspend` — request

```json
{ "reason": "Anúncio de bebida alcoólica em violação aos termos." }
```

---

## Códigos de Erro

| HTTP | code | Quando |
|---|---|---|
| 400 | `ACCOUNTS_VALIDATION_ERROR` | Corpo malformado ou campo inválido (`errors` por campo) |
| 401 | `ACCOUNTS_UNAUTHENTICATED` | Token de acesso ausente, inválido ou expirado |
| 401 | `ACCOUNTS_INVALID_CREDENTIALS` | E-mail ou senha incorretos, ou e-mail sem conta |
| 401 | `ACCOUNTS_GOOGLE_TOKEN_INVALID` | ID token do Google inválido ou expirado |
| 401 | `ACCOUNTS_MFA_CODE_INVALID` | Código do segundo fator errado |
| 401 | `ACCOUNTS_REFRESH_TOKEN_INVALID` | Token de renovação expirado, revogado ou reutilizado |
| 403 | `ACCOUNTS_FORBIDDEN` | Papel sem permissão (por exemplo, não-admin em `/admin`) |
| 403 | `ACCOUNTS_ACCOUNT_SUSPENDED` | Conta suspensa |
| 403 | `ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED` | Aceite da versão vigente pendente |
| 403 | `ACCOUNTS_NOT_ADVERTISER` | Perfil de anunciante pedido por conta que não é anunciante |
| 404 | `ACCOUNTS_NOT_FOUND` | Conta inexistente |
| 404 | `CREATORS_STATE_NOT_FOUND` | UF inexistente (consultas de regiões) |
| 422 | `ACCOUNTS_ADULT_DECLARATION_REQUIRED` | `isAdult` diferente de `true` |
| 422 | `ACCOUNTS_TERMS_VERSION_OUTDATED` | Versão de termos enviada não é a vigente |
| 422 | `ACCOUNTS_PASSWORD_POLICY` | Senha fora da regra (mínimo 8, diferente do e-mail) |
| 422 | `ACCOUNTS_TOKEN_INVALID_OR_EXPIRED` | Token de confirmação, redefinição ou desafio inválido |
| 422 | `ACCOUNTS_GOOGLE_SIGNUP_REQUIRED` | Primeiro acesso com Google sem dados de cadastro |
| 422 | `ACCOUNTS_MFA_ALREADY_ENROLLED` | Segundo fator já configurado |
| 422 | `ACCOUNTS_SEGMENT_NOT_AVAILABLE` | Segmento inexistente ou inativo |
| 422 | `ACCOUNTS_REGION_INVALID` | Combinação de escopo, UF e município inválida |
| 422 | `ACCOUNTS_CANNOT_SUSPEND_SELF` | Administrador tentando suspender a própria conta |
| 422 | `ACCOUNTS_ALREADY_SUSPENDED` / `ACCOUNTS_NOT_SUSPENDED` | Estado incompatível com a ação |
| 429 | `ACCOUNTS_TOO_MANY_ATTEMPTS` | Limite de tentativas atingido (`Retry-After`) |
| 500 | `ACCOUNTS_INTERNAL_ERROR` / `CREATORS_INTERNAL_ERROR` | Erro inesperado: investigar pelo `traceId` |

`ACCOUNTS_EMAIL_NOT_CONFIRMED` (RN-07) é usado pelas capacidades que exigem e-mail confirmado
(CAP-002, CAP-005, CAP-006). Ele não aparece em nenhuma operação deste contrato.

---

## Como usar este contrato

- **Backend:** implementar no módulo `Accounts`, e as operações de `/regions` no módulo `Creators`.
- **Web (Next.js):** gerar os tipos com `openapi-typescript` a partir do YAML e simular a API com
  Prism durante o desenvolvimento.
- **Testes de contrato:** cenários da TechSpec comparando a implementação com este YAML. O lint
  não substitui esses testes.
