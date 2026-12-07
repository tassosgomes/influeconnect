# Revisão Full — CAP-002 Vitrine do criador (`work/cap-002-vitrine-criador`)

Run: run.h6dopCES
Tentativa: 3/3
Branch: `feat/cap-002-vitrine-criador`
`base_ref`: `74e79074324af28eccc675cd3daa3b25b3f49e5c`
`target_ref`: `origin/main` (já contido no HEAD; a base não avançou)
`validated_commit`: `c528a8fddd7c00a04798ca5b47ca9b93abf05aac`
`validated_tree`: `09727ed9c1e72aa22a2805ee4b20cca1b2b81b05`
Full anterior: run.WC7LLUhM (APROVADA em `7f209d814dc98757aacdc0d10050c3ef41633d2c`, árvore `33c2941ae2728cdb6222e8f6de6fc7b687a1caf5`, 0 bloqueantes, 12 recomendações).
Estabilidade: confirmada. `HEAD`, `HEAD^{tree}` e `git status --porcelain` (vazio) iguais ao início e ao fim. A cópia descartável da web, o servidor de desenvolvimento e a imagem `influeconnect-web:val` foram removidos.

## Veredito

**FULL VALIDATION APROVADA** — 0 bloqueantes; 0 mutantes sobreviventes; 12 recomendações da full anterior mantidas, sem recomendação nova que mereça destaque (4 observações abaixo).

## Escopo desta tentativa

`git diff 7f209d8..HEAD -- . ':!work'` toca 7 arquivos: `ShowcasePhotoTest.cs`, `photo-editor.tsx`, `photo-editor.module.css`, `profile-text.mts` (+ teste), `use-municipalities.ts` (+ teste novo). Nada em `.github/`, `Directory.Build.*`, `Directory.Packages.props`, `global.json`, `nuget.config`, `contracts/`, `src/contract-testing/`, compose, `deploy/`, `web/package*.json`, `web/Dockerfile` nem em `src/` do backend. A matriz inteira não foi forçada; componentes alterados foram reexecutados por completo, os demais reaproveitados.

## Matriz de verificação

Fonte: `.github/workflows/ci.yml` (`backend`, `web`, `contracts`, `docker`; `publish-images` e `deploy-homolog` só rodam em push na main).

| Componente | Passos obrigatórios | Comando | Resultado | Exit | Origem |
|---|---|---|---|---|---|
| Web (Next.js, Node 24) | `npm ci --ignore-scripts`, lint, typecheck, test, build | `cd web && npm ci --ignore-scripts && npm run lint && npm run typecheck && npm test && npm run build` (cada um em comando separado) | lint e typecheck sem erros; **42/42** testes (eram 39), 0 falhas; build ok | 0/0/0/0/0 | esta run |
| Docker, imagem web | build com o Dockerfile do CI | `docker build -f web/Dockerfile ./web` | imagem construída | 0 | esta run |
| Backend, build | restore e build (inclui os projetos de teste) | `dotnet tool restore && dotnet restore InflueConnect.slnx && dotnet build InflueConnect.slnx --no-restore -c Debug` | 0 avisos, 0 erros | 0 | esta run |
| Backend, suíte EndToEnd | `dotnet test` do projeto alterado | `dotnet test --project tests/InflueConnect.EndToEndTests --no-build -c Debug` | **298/298**, 0 falhas, 0 ignorados (3 min 11 s) | 0 | esta run |
| Backend, suítes Unit, Architecture, Integration | `dotnet test InflueConnect.slnx` | — | **reaproveitada** (nenhum arquivo de produção nem desses projetos mudou) | 0 | run.WC7LLUhM @ `7f209d8` |
| Backend, migrations | pendências EF + imutabilidade | `check-pending-migrations.sh`, `check-migrations-immutable.sh` | **reaproveitada**: nenhuma migration, DbContext ou modelo mudou | 0 / 0 | run.WC7LLUhM @ `7f209d8` |
| Contrato OpenAPI | Spectral | — | **reaproveitada**: `contracts/` e `work/**/api-contract.yaml` não mudaram | 0 | run.WC7LLUhM @ `7f209d8` |
| Docker, compose, deploy, 3 imagens do backend | validação e build | — | **reaproveitada**: sem mudança em Dockerfile, compose ou `deploy/` | 0 | run.WC7LLUhM @ `7f209d8` |
| Smoke de deploy sobre banco CAP-001 (extra) | migração 2×, boot Staging, SkiaSharp | — | **reaproveitada** | 0 | run.R6u87bm0 @ `fb29032` |
| `publish-images`, `deploy-homolog` | GHCR e SSH | — | **não reproduzível** (proibido acessar homologação/R2) | — | — |
| SonarCloud (3 apontamentos da PR #18) | scanner remoto | — | **não reproduzível**; as três correções foram conferidas no código e nos testes (abaixo) | — | — |

Ryuk: não interferiu; a suíte EndToEnd passou sem `TESTCONTAINERS_RYUK_DISABLED`.
Resumo do arquivo `package.json` da web: o aviso `MODULE_TYPELESS_PACKAGE_JSON` na saída do `node --test` é preexistente e não falha o comando.

## Conferência independente das duas mudanças citadas no contexto

### 1. Três apontamentos do SonarCloud (web)

**Contador de caracteres (`profile-text.mts`) — idêntico ao anterior e linear.**
- Comparação diferencial entre a regex antiga (`^\p{White_Space}+|\p{White_Space}+$`) e `trimUnicodeWhitespace` em **200 000 cadeias aleatórias** (espaços Unicode, NEL, NBSP, U+3000, BOM, ZWSP, combinantes, bandeiras, ZWJ, Indic, substitutos soltos): **0 divergências**.
- Linear: `\u0085` + 100 000 espaços + `a` + 100 000 espaços + `b` + 100 000 espaços + `　` conta 100 002 em **27 ms**. A regex antiga gastou 1 398 ms com só 30 000 espaços internos (quadrática).
- Mutações, rodando `profile-text.test.mjs`: sem corte à esquerda → 11 falhas; sem corte à direita → 11 falhas; BOM tratado como espaço → 1 falha. **Todas mortas.**

**Cidades (`use-municipalities.ts`) — falha e nova tentativa.** `.then(set).catch(set null)` grava `{ stateCode, data: null }` quando o carregamento rejeita, o que liga `error` e para `loading`; `retry` zera o catálogo e dispara nova busca; `ignore` descarta resposta velha (o teste cobre troca de estado). Os três consumidores (`advertiser-profile-form.tsx`, CAP-001; `showcase-positioning-form.tsx` e `audience-editor.tsx`, vitrine) usam o mesmo hook, então os dois fluxos pedidos estão cobertos. Mutações, rodando o teste do hook: `if (ignore)` no `catch` → 2 falhas; `catch` que engole sem gravar estado → 2 falhas. **Mortas.**

**Ajuste da foto (`photo-editor.tsx` e CSS) — conferido no navegador real** (Chrome 390 px e 1024 px, página de teste descartável que montava o `PhotoEditor` de produção; não é código do repositório):
- Teclado: Tab percorre `esquerda → cima → baixo → direita → Aumentar → Usar esta foto` (Diminuir fica de fora enquanto está desabilitado). Com foco em qualquer botão de direção, as setas movem a foto e o foco **permanece no botão**; com foco em "Aumentar", as setas também movem (verificado após ampliar); Enter aciona o zoom. A seta vertical sem efeito na foto 4:3 cheia é o limite do recorte, esperado.
- Arraste com o ponteiro altera o enquadramento.
- Foco visível: `outline: solid 2px` em todos os botões, no tom de ação (`:focus-visible` global), conforme captura.
- `fieldset` + `legend` "Enquadramento da foto" (somente leitor de tela) + `aria-describedby="crop-help"`; o canvas deixou de ter `tabindex`/`role`, o que removeu uma tabulação sem ação.
- Sem rolagem horizontal no documento; coluna de 560 px acima de 768 px. Os únicos `scrollWidth > clientWidth` são o canvas (a foto ampliada é cortada por `overflow: hidden`, por desenho) e a legenda `sr-only`.
- Visual: `evidence/6.0/perfil-ajustar-foto.png` (do código atual) e a minha captura conferem com `design/perfil-ajustar-foto.png`: mesma hierarquia, cabeçalho, título, texto, círculo tracejado, 4 setas, Diminuir/Aumentar, dica e CTA "Usar esta foto". Sem diferença de estrutura ou de texto. O título com anel de foco na evidência é o foco inicial por desenho.
- Mutações (sem teste unitário para este componente, medidas no navegador): removido `onKeyDown` dos botões de direção → setas não movem mais (`afterArrowRight`/`afterLeftUp` passam a `false`). **Morta.**

### 2. `ShowcasePhotoTest.cs` — tolerância em `X-Amz-Expires`

`BeInRange(3540, 3600)` virou `BeCloseTo(3600, 60)` (3540 a 3660). A produção cria a URL de leitura com `clock.GetUtcNow().AddHours(1)` (`ShowcaseOutputReader.cs:35`) e o SDK arredonda o delta contra o relógio do assinador, daí o 3601 visto no CI. A faixa simétrica de 60 s mantém a discriminação: um TTL de 10 min (o da URL de envio) ou de 24 h falha; só a janela de relógio é tolerada. A asserção continua exigindo a presença do parâmetro e não enfraquece o critério "URL assinada de 1 hora" (RF-02 / ADR-005). Aprovado; a suíte EndToEnd inteira passou (298/298), incluindo `ShowcasePhotoTest`.

## Resolução dos bloqueantes anteriores

Os 8 bloqueantes da 1ª full já estavam resolvidos na run.WC7LLUhM; nenhum arquivo envolvido neles (`ShowcasePhotoProcessor`, endpoints, `ApplyShowcasePhoto`, `ShowcaseEndpoints`, `CreatorsTelemetry`, `showcase-package-form`, `showcase-profile-form`, `media-kit-editor`, `grapheme-properties`) mudou desde `7f209d8`. Sem regressão no diff novo: o `photo-editor` não altera o fluxo `authorize → PUT → apply` nem as ações do servidor.

## Sensor de discriminação

Fatias cujos arquivos mudaram desde a full anterior: **6.0 (foto, web)**, **contador do perfil** e **cidades**. As mutações acima rodaram em cópia descartável da web em `/tmp` (a árvore real nunca foi editada; `git status --porcelain` e `HEAD` iguais ao início). Mutantes executados: 6 (cidades 2, contador 3, ajuste da foto 1); **todos mortos; 0 sobreviventes**.
As demais mutações das fulls anteriores (V-01 a V-10 e as do B-01 a B-08) mutam arquivos que não mudaram desde `7f209d8`: **reaproveitadas** de run.WC7LLUhM @ `7f209d8` e run.R6u87bm0 @ `fb29032`.

## Bloqueantes

Nenhum.

## Recomendações não bloqueantes

As 12 de run.WC7LLUhM continuam valendo, sem evidência nova que as promova (rate limit antes do `AccountGate`, leitura em laço no S3, `problem+json` em `packageId` inválido, ArchUnit de `Infra.Storage`, `revalidatePath`, a11y dos menus e diálogos, recapturar evidências antigas, `-r linux-x64`, guarda dupla de `crop`, `Cache-Control` em erro de `GET /showcases/me`, SonarCloud remoto). Observações desta tentativa:

1. **`photo-editor.tsx`:** não há teste automatizado do componente; a cobertura por teclado e arraste foi só manual e por mutação no navegador. Gatilho: próxima mudança no editor. Um teste `node --test` com `jsdom` ou um teste de navegador no CI fixaria o comportamento.
2. **`web/package.json`:** `node --test` avisa `MODULE_TYPELESS_PACKAGE_JSON` ao carregar `.mts`; adicionar `"type": "module"` (ou `--no-warnings`) silencia sem mudar o resultado.
3. **SonarCloud:** os três apontamentos da PR #18 foram verificados no código e por teste; confirmar na PR que o Quality Gate voltou a verde (não reproduzível aqui).
4. **`ShowcasePhotoTest.cs`:** se o CI voltar a variar além de 60 s, o relógio injetado (`TimeProvider`) tornaria a asserção exata.

## Duração

Gate da web, imagem e EndToEnd mais a conferência no navegador e as mutações em uma sessão, ~25 min.
