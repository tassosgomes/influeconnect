---
status: in_progress
task_kind: vertical
blocked_by: ["1.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Profile" --minimum-expected-tests 6'
gate_expect: "pelo menos 6 testes de ponta a ponta passam (exit 0); menos que 6 selecionados sai com 9; nenhum sai com 8"
---

# 2.0 Criador salva nome público e bio

**Fatia:** V-02 · **Cobre:** RF-02 (nome e bio), RN-45 · **Spec:** `techspec.md`, seção V-02 · **ADR:** ADR-001

## Comportamento

Em `/criador/vitrine/perfil`, o criador salva nome público (2 a 60) e bio (20 a 300) com `saveShowcaseProfile`.

- Espaços nas pontas são removidos, e os limites contam **caracteres visíveis**, com o mesmo resultado na API e no
  contador da tela (um emoji composto conta 1). Fora do limite, `400 CREATORS_VALIDATION_ERROR` por campo.
- Telefone, e-mail ou site em qualquer um dos textos responde `422 CREATORS_CONTACT_INFO_NOT_ALLOWED`, com o trecho
  encontrado por campo. A tela mostra o trecho e explica que o contato é pela plataforma. Os padrões recusados **e os
  que não podem ser recusados** (`@perfil`, preço, intervalo de anos, quantidade, horário) estão em
  `techspec.md`, V-02.
- O trecho recusado vai só na resposta: nunca em log, trace ou evento.
- Sair com alteração não salva pede confirmação, em link interno e ao fechar a aba.
- Em rascunho, "Salvar e continuar" leva à próxima etapa.

A conferência de texto sem contato nasce aqui e é reutilizada por pacotes (5.0) e mídia kit (7.0).

**Testes da web:** esta task cria o script `npm test` da web com o executor do próprio Node (`node --test`), sem
dependência nova, e o passo correspondente no job web do CI. Ele cobre lógica pura; a interface continua comprovada
no navegador.

## Fora do escopo desta task

Foto e enquadramento (6.0). A parte da foto em `perfil-erros.png` é da 6.0.

## Decisões fechadas

- RN-45 e a lista de padrões da V-02. Não amplie nem reduza a lista de domínios.
- A tela não decide validade: mostra o que a API devolve. O contador só orienta.

## Modificar / Referenciar

- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`
- **modificar:** `web/package.json`, `web/tsconfig.json` (se o teste exigir) e `.github/workflows/ci.yml` (passo `npm test` no job web)
- **ref:** `web/src/app/anunciante/perfil/` (formulário e ação de servidor); `api-contract.yaml` (`saveShowcaseProfile`)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Perfil | `design/perfil.png` (54:116) | 390px | Nome, bio e foto salvos |
| Perfil com erros | `design/perfil-erros.png` (54:160) | 390px | Bio com "21 90000-0000"; a parte da foto é da V-06 |
| Sair sem salvar | `design/perfil-sair-sem-salvar.png` (55:1863) | 390px | Bio alterada e toque em Voltar |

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Profile" --minimum-expected-tests 6`
- [ ] Limites 1/2/60/61 e 19/20/300/301 se comportam igual na API e no contador, inclusive com emoji.
- [ ] Cada padrão recusado e cada padrão aceito da V-02 tem um caso de teste.
- [ ] Nenhum log ou trace contém a bio ou o trecho recusado.
- [ ] Cenário no navegador: erro com o trecho, correção, e aviso ao sair sem salvar.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
