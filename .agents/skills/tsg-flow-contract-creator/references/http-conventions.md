# Convenções HTTP do contrato

Norma do contrato HTTP/OpenAPI, agnóstica de stack. As regras que o ruleset
[`rulesets/openapi.yaml`](../rulesets/openapi.yaml) verifica (kebab-case, versão, `security`,
`application/problem+json`, `_page`/`_size`, documentação mínima) ficam lá; aqui estão as decisões
que ele não alcança. Se texto e ruleset divergirem, vale o ruleset — corrija o texto.

## 1. URLs e nomenclatura

- Recursos em **inglês** e no **plural**: `/customers`, `/invoices`. Campos JSON em `camelCase`.
- Aninhamento só para navegar um recurso filho: `/playlists/{playlistId}/videos`; no máximo 3 níveis.
- Outro idioma nos paths só se registrado no `docs/product/architecture-baseline.md`, numa ADR
  aceita ou na tabela de premissas do contrato. O ruleset não verifica idioma.

## 2. Versionamento

Major com prefixo `v` na URL efetiva, em **uma** forma por contrato, sem misturar:
`servers: [{ url: /api/v1 }]` (recomendada) ou `/v1/customers` em cada path. Breaking change exige
nova major.

## 3. Mutações fora do CRUD

Ação que não é CRUD usa `POST` com a ação na URL: `POST /users/{userId}/change-password`, não um
`PUT` com payload complexo.

## 4. Formato de dados

- JSON UTF-8; erros em `application/problem+json`.
- Datas em ISO 8601 (`2024-01-15T10:30:00Z`); explicite quando for horário local com offset.
- Dinheiro como inteiro em centavos ou string decimal — documente a escolha no contrato.
- Array vazio é `[]`, nunca `null`. Não exponha ID interno de banco sem necessidade.
- Operação pública declara `security: []`: omitir é ambíguo, `[]` é uma decisão.

## 5. Códigos de status

- `201` exige o header `Location`; `429`, o `Retry-After`; `204` é o sucesso sem corpo.
- `400` é sintaxe inválida (JSON malformado, parâmetro ausente); `422` é requisição bem formada que
  viola regra de negócio.
- `500` nunca expõe stacktrace nem detalhe de provedor.
- Documente só os códigos com cenário real na operação; lista genérica de erros é ruído.

## 6. Erros: RFC 9457

```json
{
  "type": "about:blank",
  "title": "Invalid request",
  "status": 400,
  "detail": "One or more fields failed validation.",
  "instance": "/api/v1/customers",
  "code": "VALIDATION_ERROR",
  "traceId": "00-9f2b5d6c4e7a8b90123456789abcdef0-0123456789abcdef-01",
  "errors": { "email": ["Invalid e-mail format."] }
}
```

- `type`, `title` e `status` são obrigatórios por convenção do time, não pela RFC.
- `code` (estável), `traceId` e `errors` (validação por campo) são extensões: declare-as no schema.
- O cliente trata o `code`, nunca o texto de `title`/`detail`.

## 7. Paginação

Coleção potencialmente ilimitada pagina com `_page` (começa em 1) e `_size` (default `10`, máximo
por serviço), e responde:

```json
{ "data": [], "pagination": { "page": 1, "size": 10, "total": 100, "totalPages": 10 } }
```

**Exceção:** coleção com teto fixo e pequeno, declarado em `maxItems` e justificado no PRD, dispensa
paginação. O ruleset emite `warn`; registre a exceção nas premissas do contrato.

## 8. Filtros, ordenação e exemplos

- Filtros `?status=active&category=tech`; ordenação `?sort=name&order=asc`; campos `?fields=id,name`.
- `examples` realistas em requests e responses — nunca `string`, `123` ou `foo`.

## Fora do escopo desta norma

- **Resiliência de cliente HTTP** (timeout, retry, circuit breaker, propagação de `traceparent`),
  **estilo de mapeamento de endpoint** e **geração do OpenAPI a partir do código**: skills de stack
  (`dotnet`, `java`). Seja qual for a origem, o YAML commitado passa no mesmo ruleset.
