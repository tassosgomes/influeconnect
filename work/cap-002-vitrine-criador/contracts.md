---
tsg_artifact: contract
product: influeconnect
capability: CAP-002
version: 1.1
status: approved
updated: 2026-12-07
sources: work/cap-002-vitrine-criador/prd.md@1.0
---

# Contratos de integração — CAP-002 Vitrine do criador

> PRD: `work/cap-002-vitrine-criador/prd.md` (v1.0)
> Data: 2026-12-06
> Estado do conjunto: **Aprovado para implementação** (2026-12-06)

Este conjunto registra o acordo para esta implementação. PRDs posteriores podem evoluí-lo. Ele não
afirma qual contrato está em produção.

## Seleção e escopo

- **HTTP (OpenAPI): aplicável.** A web e, depois, o mobile consomem a API para montar e publicar a
  vitrine.
- **Mensageria (AsyncAPI): não aplicável.** Os eventos `vitrine.*` e os `contas.*` consumidos são
  internos ao monólito, por outbox no Postgres (ADR-001). O formato fica na TechSpec.
- **Dados (ODCS): não aplicável.** Nenhum dado sai da aplicação.
- **Armazenamento de objetos:** o cliente envia a foto por URL assinada. O contrato fixa a URL, os
  cabeçalhos e a validade; provedor, bucket e CORS ficam na TechSpec.

| Documento | Modalidade/versão do padrão | Versão do contrato | Escopo | Status |
|---|---|---|---|---|
| [api-contract.yaml](api-contract.yaml) | OpenAPI 3.1.0 | 1.0.1 | Recorte da CAP-002, módulo `Creators` | Aprovado · lint sem erros |
| [api-contract.md](api-contract.md) | Derivado do YAML | 1.0.1 | Igual ao YAML | Aprovado |

## Participantes e interfaces

| Identificador técnico | Provedor | Consumidores conhecidos | Comportamento | Requisitos |
|---|---|---|---|---|
| `startShowcase`, `getMyShowcase` | API · `Creators` | Web; mobile (futuro) | Começar, retomar e pré-visualizar | RF-01, RF-07, RN-30, RN-31, RN-41 |
| `saveShowcaseProfile` | API · `Creators` | Web; mobile | Nome público e bio | RF-02, RN-45 |
| `createPhotoUpload`, `applyShowcasePhoto` | API · `Creators` | Web; mobile | Envio, validação, recorte e troca da foto | RF-02 |
| `saveShowcaseNetworks` | API · `Creators` | Web; mobile | Redes, porte e pausa por sair da faixa | RF-03, RN-34–RN-37, RN-42, RN-43, RN-48 |
| `saveShowcasePositioning`, `listCreatorNiches` | API · `Creators` | Web; mobile; CAP-004 | Cidade-base e nichos | RF-04, RN-38, RN-39 |
| `createPackage`, `updatePackage`, `pausePackage`, `reactivatePackage`, `deletePackage` | API · `Creators` | Web; mobile | Pacotes | RF-05, RN-40–RN-42, RN-45 |
| `saveShowcaseMediaKit` | API · `Creators` | Web; mobile | Trabalhos e público | RF-06, RN-45, RN-46 |
| `publishShowcase`, `pauseShowcase` | API · `Creators` | Web; mobile | Publicar, pausar e republicar | RF-08, RN-32, RN-33, RN-35 |

RN-47 (conta suspensa) não tem operação: nesta entrega só o dono acessa a vitrine, e a conta suspensa é
barrada com `ACCOUNTS_ACCOUNT_SUSPENDED`.

## Origem e decisões

| Entrada consultada | Versão | Decisão herdada ou nova | Motivo |
|---|---|---|---|
| `work/cap-002-vitrine-criador/prd.md` | 1.0 | Herdadas: RN-30 a RN-48 e DP-01 a DP-12 | Fonte do comportamento |
| `docs/product/architecture-baseline.md` | 1.0 | Herdadas: `/api/v1`, problem+json com `code` por módulo, dinheiro em centavos, arquivos em S3 | Padrões |
| `work/cap-001-cadastro-acesso/contracts.md` | 1.1 | Herdadas: autenticação, `ACCOUNTS_EMAIL_NOT_CONFIRMED`, `ACCOUNTS_ACCOUNT_SUSPENDED`, `ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED` e as listas de regiões | Mesmo comportamento em toda a API |
| Este contrato | — | **Nova:** foto por URL assinada, aplicada em um segundo passo | A norma só aceita JSON na API, e o arquivo não ocupa o servidor |
| Este contrato | — | **Nova:** cada etapa é um `PUT` do bloco inteiro, e vale a última gravação | Casa com o salvamento por etapa; a vitrine tem um único editor |
| Este contrato | — | **Nova:** sair da faixa responde `409` até vir `confirmPause: true` | O aviso antes de pausar (RF-03) vale para qualquer cliente |
| Este contrato | — | **Nova:** `missing` lista o que falta, na vitrine e nos erros de mínimo | A regra fica só na API, e a tela não a duplica |

## Evolução e compatibilidade

**1.0.1 (2026-12-07):** emenda da revisão da CAP-002 (B-03). `PUT /showcases/me/photo` (`applyShowcasePhoto`)
passa a documentar `429 CREATORS_TOO_MANY_REQUESTS` com cabeçalho `Retry-After` (reutilizando
`#/components/responses/TooManyRequests`), alinhando o contrato ao limite por conta aplicado ao processamento
de foto. Não quebra consumidores: acrescenta apenas a resposta de contenção já aplicada no runtime.

**1.0.0:**

Primeira versão das operações de vitrine. Acrescenta operações ao módulo `Creators` e **não altera** o
contrato da CAP-001. Não há consumidor existente. CAP-003 e CAP-004 leem a vitrine dentro do monólito, pela
fachada do módulo, e não por estas operações.

## Validação e verificação

| Documento | Comando e versão da ferramenta | Ruleset | Resultado |
|---|---|---|---|
| [api-contract.yaml](api-contract.yaml) | `npx @stoplight/spectral-cli lint work/cap-002-vitrine-criador/api-contract.yaml --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` (Spectral 6.17.1) | `rulesets/openapi.yaml` (spectral:oas + regras TSG) | Executado em 2026-12-06 (1.0.0) e em 2026-12-07 (1.0.1): **0 erros, 0 avisos** |

**Exceções de paginação** (http-conventions §7): `/creator-niches` tem teto de 100. Redes (2), nichos (3),
pacotes (10) e trabalhos (6) vêm dentro da vitrine, com os limites do PRD.

**Cenários de verificação da implementação** (detalhados na TechSpec):
- cada operação responde os status e `code` documentados;
- anunciante e administrador recebem `CREATORS_FORBIDDEN`;
- o pacote de outra conta responde igual a um inexistente;
- porte e faixa nos limites 999, 1.000, 9.999, 10.000, 100.000 e 100.001;
- nenhuma operação deixa uma vitrine publicada abaixo do mínimo;
- arquivo que mente o tipo ou o tamanho é recusado em `applyShowcasePhoto`, e a foto anterior continua;
- a foto guardada não tem metadados de localização.

## Pendências e handoff

Nenhuma pendência. Conjunto aprovado em 2026-12-06. O próximo passo é o `tsg-flow-techspec-creator` com
este arquivo e o `api-contract.yaml`.
