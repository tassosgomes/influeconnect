# Revisão Full — CAP-002 Vitrine do criador (`work/cap-002-vitrine-criador`)

Run: run.R6u87bm0
Tentativa: 1/3
Branch: `feat/cap-002-vitrine-criador`
`base_ref`: `74e79074324af28eccc675cd3daa3b25b3f49e5c`
`target_ref`: `origin/main` (já contido no HEAD)
`validated_commit`: `fb29032921119fcd006aa8b6a86fe4034e1a4cff`
`validated_tree`: `75db91467f09801cb7cba649698d9b6da0f5ec4d`
Estabilidade durante a revisão: confirmada (`HEAD`, `HEAD^{tree}` e `git status --porcelain` idênticos à linha de base; apenas `M work/cap-002-vitrine-criador/run-state.json` do coordinator).

## Veredito

**FULL VALIDATION REPROVADA** — **8 bloqueantes** (1 mutante sobrevivente no sensor de discriminação, 1 duplicação >3% para SonarCloud, 2 de segurança/contrato na API, 1 de observabilidade obrigatória e 3 de frontend/confronto visual) e **10 grupos de recomendações não bloqueantes** (incluindo triagem consolidada das 31 recomendações distintas de `1.0` a `10.0`).

---

## Matriz de Verificação (CI + Deploy Runtime)

Fonte principal: `.github/workflows/ci.yml` (`jobs: backend, web, contracts, docker, publish-images, deploy-homolog`).

| Componente | Fonte CI | Passos obrigatórios executados | Comando | Limites / Critério | Exit | Status |
|---|---|---|---|---|---|---|
| Backend (.NET 10) | `ci.yml` `backend` | `tool restore`, `restore`, `build` (`TreatWarningsAsErrors`), `test` (Unit, Arch, Integration, E2E) | `dotnet tool restore && dotnet restore InflueConnect.slnx && dotnet build InflueConnect.slnx --no-restore --configuration Debug && dotnet test InflueConnect.slnx --no-build --configuration Debug` | 0 warnings, 0 erros, 498/498 testes passando | `0` | **Passou** (498 passed, 0 failed, 0 skipped) |
| Backend Migrations | `ci.yml` `backend` | Pending model changes (9 DbContexts) + imutabilidade | `bash scripts/db/check-pending-migrations.sh`; `BASE_REF=74e79074324af28eccc675cd3daa3b25b3f49e5c bash scripts/ci/check-migrations-immutable.sh` | 0 pendências, 0 migrations antigas alteradas | `0` / `0` | **Passou** |
| Web (Next.js) | `ci.yml` `web` | `lint`, `typecheck`, `test`, `build` | `cd web && npm run lint && npm run typecheck && npm test && npm run build` | 0 erros ESLint/TS, 24/24 testes Node, build OK | `0` | **Passou** (24/24 testes) |
| Contrato OpenAPI | `ci.yml` `contracts` | Lint Spectral (`openapi.yaml`) | `npx --yes @stoplight/spectral-cli lint 'work/**/api-contract.yaml' --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` | 0 erros (`--fail-severity=error`) | `0` | **Passou** (0 erros; 0 avisos em CAP-002; 1 aviso pré-existente em CAP-001) |
| Docker & Compose | `ci.yml` `docker` | Validação compose local/deploy/proxy + build 4 imagens (`api`, `worker`, `web`, `migrator`) | `docker compose config --quiet`; `docker compose -f deploy/docker-compose.deploy.yml --profile migrate config --quiet`; `docker compose -f deploy/docker-compose.proxy.yml config --quiet`; `docker build` × 4 | Compose válido + 4 imagens construídas | `0` | **Passou** |
| Deploy Runtime (Extra) | `context.txt` | Migração sobre banco CAP-001 (2× idempotente), boot `Staging` (`api` + `worker`), processamento real de PNG com EXIF via `SkiaSharp` em `influeconnect-api:ci`, zero URL assinada em logs, fail-fast sem `Storage__*` | Smoke test em rede Docker isolada (`postgres:18` + `minio` + `influeconnect-migrator:ci` + `influeconnect-api:ci` + `influeconnect-worker:ci`) | Upgrade preserva 27 UF/5571 mun. + 18 nichos; WebP gerado sem metadados; `ldd libSkiaSharp.so` sem pendências; fail-fast sem `Storage__*` (`api=139`, `worker=139`) | `0` | **Passou** |
| Publish / Deploy VPS | `ci.yml` `publish-images`, `deploy-homolog` | Push GHCR e SSH VPS homologação | — | Não reproduzível localmente (proibido acessar homologação/R2 real) | — | **Não reproduzível** |
| SonarCloud Quality Gate | Check da PR (`tasks.md:75`) | `<= 3%` linhas novas duplicadas | Análise estática do diff (não há scanner SonarCloud local) | `<= 3%` | — | **Risco bloqueante identificado (ver B-02)** |

> Esta execução cobre todos os passos reproduzíveis do CI e o smoke test real de deploy em containers; `publish-images`, `deploy-homolog` e o scanner remoto do SonarCloud não são executáveis localmente.

---

## Sensor de Discriminação (Modo Full)

Executado em worktree Git temporário isolado (`/tmp/val-sensor-r6u87`, removido ao final). Linha de base confirmada inalterada após descarte.

| Fatia | Arquivo:Linha | Mutação comportamental | Critério de aceite | Suíte focalizada | Resultado |
|---|---|---|---|---|---|
| V-01 | `src/Modules/Creators/InflueConnect.Creators.Application/UseCases/Showcases/StartShowcase/StartShowcase.cs:24` | `Error.Conflict(` → `Error.Validation(` | RN-30 / `409 CREATORS_SHOWCASE_ALREADY_EXISTS` | `EndToEnd=Creators - Showcase` | **Morto** (2/12 falhas) |
| V-02 | `src/Modules/Creators/InflueConnect.Creators.Domain/Validation/ContactFreeText.cs:23` | `FindContact` retorna `null` | RN-45 bloqueio de contato em nome/bio | `EndToEnd=Creators - Profile` | **Morto** (1/14 falha) |
| V-03 | `src/Modules/Creators/InflueConnect.Creators.Domain/Entities/Showcase.cs:120` | `<= MaxFollowers` → `< MaxFollowers` | RN-34/RN-35 fronteira `100.000` | `EndToEnd=Creators - Networks` | **Morto** (1/28 falha) |
| V-04 | `src/Modules/Creators/InflueConnect.Creators.Domain/ValueObjects/ShowcasePositioning.cs:39` | Desabilita guarda `mainNicheId is null && nicheIds.Count > 1` | RN-39 `CREATORS_MAIN_NICHE_REQUIRED` | `EndToEnd=Creators - Positioning` | **Morto** (1/13 falha) |
| V-05 | `src/Modules/Creators/InflueConnect.Creators.Domain/Entities/Showcase.Packages.cs:21` | `Count >= PackageLimit` → `Count > PackageLimit` | RN-40 teto de 10 pacotes | `EndToEnd=Creators - Packages` | **Morto** (1/23 falha) |
| V-06a | `src/Modules/Creators/InflueConnect.Creators.Infra.Photos/ShowcasePhotoProcessor.cs:42` | `< ShowcasePhotoRules.MinimumSide` → `< 100` | RF-02 lado mínimo `400 × 400` | `EndToEnd=Creators - Photo` | **Morto** (1/16 falha) |
| **V-06b** | **`src/Modules/Creators/InflueConnect.Creators.Infra.Photos/ShowcasePhotoProcessor.cs:37`** | **`> ShowcasePhotoRules.MaximumPixels` → `> long.MaxValue`** | **RF-02 / ADR-005 teto de 50 MP (`CREATORS_PHOTO_TOO_LARGE`)** | **`UnitTests` + `EndToEnd=Creators - Photo`** | **SOBREVIVEU (unit=0, e2e=0)** |
| V-07 | `src/Modules/Creators/InflueConnect.Creators.Domain/ValueObjects/ShowcaseWork.cs:41` | Remove `when InstagramPath().IsMatch(path)` | RN-46 recusar link de perfil | `EndToEnd=Creators - MediaKit` | **Morto** (3/42 falhas) |
| V-08 | `web/src/app/criador/vitrine/previa/preview.ts:18` | Remove filtro `status === "active"` | RN-41 prévia oculta pacotes pausados | `npm --prefix web test -- src/app/criador/vitrine/previa/preview.test.ts` | **Morto** (exit 1) |
| V-09 | `src/Modules/Creators/InflueConnect.Creators.Application/UseCases/Showcases/PublishShowcase/PublishShowcase.cs:18` | Desabilita `state?.EmailConfirmed != true` | RN-10 `ACCOUNTS_EMAIL_NOT_CONFIRMED` | `EndToEnd=Creators - Publishing` | **Morto** (1/26 falha) |
| V-10 | `src/Modules/Creators/InflueConnect.Creators.Domain/Entities/Showcase.Packages.cs:130` | `ActivePackage = true` em `ValidatePackageRemoval` | RN-42 não pausar/excluir último pacote ativo | `EndToEnd=Creators - Published Minimum` | **Morto** (3/8 falhas) |

---

## Achados Bloqueantes (8)

### B-01 — [Sensor de discriminação · V-06] Mutante sobrevivente no limite de 50 MP da foto
- **Arquivo/linha:** `src/Modules/Creators/InflueConnect.Creators.Infra.Photos/ShowcasePhotoProcessor.cs:37`
- **Mutação:** `if ((long)size.Width * size.Height > ShowcasePhotoRules.MaximumPixels)` → `if ((long)size.Width * size.Height > long.MaxValue)`.
- **Critério de aceite:** `techspec.md` (V-06 / ADR-005 — limite de dimensões/pixels de 50 MP contra *pixel bomb*, retornando `CREATORS_PHOTO_TOO_LARGE`).
- **Teste ausente:** Nem `InflueConnect.UnitTests` nem `tests/InflueConnect.EndToEndTests/Creators/ShowcasePhotoTest.cs` (`EndToEnd=Creators - Photo`) falharam com o teto de 50 MP removido.
- **Ação esperada:** Adicionar teste automatizado (unitário em `ShowcasePhotoProcessor` e/ou E2E em `ShowcasePhotoTest.cs`) com imagem sintética >50 MP (ex.: PNG sólido 8000×7000 que comprime abaixo de 5 MB) verificando rejeição com `CREATORS_PHOTO_TOO_LARGE` sem alocar o bitmap completo.

### B-02 — [Qualidade · SonarCloud <= 3%] Autoduplicação de 833 linhas em `grapheme-properties.mts`
- **Arquivo/linha:** `web/src/app/criador/vitrine/perfil/grapheme-properties.mts:46-879`
- **Evidência:** O arquivo contém 833 linhas consecutivas no padrão `0x..., 0x..., N,` e não há `sonar-project.properties` nem `sonar.cpd.exclusions`. O detector CPD do SonarJS normaliza literais numéricos/hexadecimais para o mesmo token, marcando o corpo inteiro como duplicado (~17,9% do código novo em `web/src/` e ~7,6% de todo o código novo fora de migrations), estourando o teto de 3% do SonarCloud (`tasks.md:75`).
- **Ação esperada:** Compactar a tabela em representação de string codificada (ex.: deltas/base64 decodificados em `Uint32Array` na carga do módulo, mantendo os 11 testes de `grapheme-count` intactos) para ~15 linhas.

### B-03 — [Contrato OpenAPI + Segurança · V-06] `PUT /api/v1/showcases/me/photo` diverge de `400` para `crop` negativo/zero e não tem rate limiting
- **Arquivos/linhas:**
  - `src/Modules/Creators/InflueConnect.Creators.Api/Endpoints/ShowcasePhotoEndpoints.cs:27-30, 57-60`
  - `src/Modules/Creators/InflueConnect.Creators.Application/UseCases/Showcases/ApplyShowcasePhoto/ApplyShowcasePhoto.cs:30-34, 53-65`
  - `src/Modules/Creators/InflueConnect.Creators.Infra.Photos/ShowcasePhotoProcessor.cs:9, 50-60`
- **Evidência:**
  1. `api-contract.yaml:1501-1516` define `crop.x: minimum: 0`, `crop.y: minimum: 0`, `crop.size: minimum: 1` (`400 CREATORS_VALIDATION_ERROR`; apenas `1..399` devolve `422 CREATORS_PHOTO_CROP_INVALID`). O endpoint valida apenas `request.Crop is null`, baixando até 5 MB do S3 e devolvendo `422` para `x < 0`, `y < 0` ou `size <= 0`.
  2. `PUT /showcases/me/photo` não possui rate limiting, enquanto `ShowcasePhotoProcessor` usa `SemaphoreSlim(2)` global e `ApplyShowcasePhoto` mantém o `PhotoUpload` reutilizável por 10 minutos após falha em `ProcessAsync`. Uma única conta com 1 `uploadId` pode disparar downloads repetidos de 5 MB no S3 e causar *starvation* do semáforo global de processamento de fotos.
- **Ação esperada:** Validar `crop.X < 0 || crop.Y < 0 || crop.Size < 1` antes de ler do S3 retornando `400 CREATORS_VALIDATION_ERROR` (e `crop.Size < 400` antes de ler do S3 retornando `422 CREATORS_PHOTO_CROP_INVALID`), e aplicar política de rate limiting por conta em `PUT /showcases/me/photo` (além de avaliar consumo/invalidação do `PhotoUpload` em erros definitivos de arquivo como `Unsupported`/`TooLarge`/`TooSmall`).

### B-04 — [Segurança / Privacidade · ADR-005] `Cache-Control: private, no-store` ausente em 5 endpoints que devolvem `photo.url` assinada
- **Arquivos/linhas:** `src/Modules/Creators/InflueConnect.Creators.Api/Endpoints/ShowcaseEndpoints.cs:67, 71-111` (comparar com `ShowcaseEndpoints.cs:67`, `ShowcasePhotoEndpoints.cs:49,69` e `ShowcaseMediaKitEndpoints.cs:33`).
- **Evidência:** `PublishAsync`, `PauseAsync`, `SaveNetworksAsync`, `SavePositioningAsync` e `SaveProfileAsync` retornam `ShowcaseResponse` contendo `photo.url` (URL assinada S3 válida por 1 h para bucket privado) sem `Cache-Control: private, no-store`. Já apontado na review 6.0 (#3) e ampliado na 9.0.
- **Ação esperada:** Definir `context.Response.Headers.CacheControl = "private, no-store"` de forma uniforme em `ToShowcaseResult` (e `StartAsync`) para toda resposta `ShowcaseResponse`.

### B-05 — [Observabilidade obrigatória · `techspec.md:534-536` / `tasks.md:114`] Contadores da TechSpec ausentes ou sem distinção exigida
- **Arquivos/linhas:**
  - `src/Modules/Creators/InflueConnect.Creators.Application/UseCases/Showcases/PublishShowcase/PublishShowcase.cs:12-13, 24-25`
  - `src/Modules/Creators/InflueConnect.Creators.Application/UseCases/Showcases/PauseShowcase/PauseShowcase.cs:10-11, 14-15`
  - `src/Modules/Creators/InflueConnect.Creators.Application/UseCases/Showcases/SaveShowcaseNetworks/SaveShowcaseNetworks.cs:29-41`
  - `src/Modules/Creators/InflueConnect.Creators.Application/UseCases/Showcases/CreatePhotoUpload/CreatePhotoUpload.cs` e `ApplyShowcasePhoto/ApplyShowcasePhoto.cs`
- **Evidência:**
  - `creators.photo_uploads` (com resultado) não foi implementado em nenhum arquivo.
  - `creators.showcases_published` é incrementado sem tag distinguindo primeira publicação vs republicação (`FirstPublishedAt` anterior nulo vs preenchido).
  - `creators.showcases_paused` é incrementado sem tag de motivo (`creator` vs `followers_out_of_range`) e **não é incrementado** em `SaveShowcaseNetworks.cs:29-41` quando a vitrine é pausada por sair da faixa (`confirmPause: true`).
- **Ação esperada:** Centralizar os 4 contadores (ex.: `CreatorsTelemetry.cs`) com tags de baixa cardinalidade sem PII e registrar a pausa por faixa em `SaveShowcaseNetworks` e os resultados em `ApplyShowcasePhoto`/`CreatePhotoUpload`.

### B-06 — [Frontend · `techspec.md:104`] Falta confirmação de saída com alterações não salvas em Novo/Editar Pacote
- **Arquivo/linha:** `web/src/app/criador/vitrine/pacotes/showcase-package-form.tsx:13-100`
- **Evidência:** `techspec.md:104` exige confirmação ao sair de uma etapa com alteração não salva (em link interno e ao fechar a aba). Todas as demais etapas usam `UnsavedShowcaseDialog`, mas `ShowcasePackageForm` não o integra — clicar em `←` ou fechar a aba descarta alterações silenciosamente.
- **Ação esperada:** Integrar `UnsavedShowcaseDialog` com estado `dirty` em `ShowcasePackageForm`.

### B-07 — [Confronto visual · `design/perfil.png`] Seletor de foto no Perfil em `draft`/`paused` diverge do design aprovado
- **Arquivos/linhas:** `web/src/app/criador/vitrine/perfil/showcase-profile-form.tsx:107-129`, `showcase-profile.module.css:20-42`, `photo-editor.module.css:108-125`
- **Evidência:** `design/perfil.png` (tela de rascunho com CTA `"Salvar e continuar"`) define grid de 2 colunas com avatar circular de 96 px e botão pill bege (`Trocar foto` / `Escolher foto`). O código atual aplica esse layout somente quando `showcase.status === "published"` (`published ? styles.publishedPicker : photoStyles.picker` e `size={published ? 96 : 72}`), exibindo em `draft`/`paused` avatar quadrado de 72 px e link sublinhado `.auth-link`.
- **Ação esperada:** Aplicar o layout aprovado (avatar circular 96 px + botão pill) em todos os estados (`draft`, `paused`, `published`) e atualizar `evidence/2.0/perfil*.png`.

### B-08 — [Confronto visual · `design/midia-kit.png` + `techspec.md:108`] CTA do Mídia kit em rascunho continua `"Salvar público"` e não leva à Prévia
- **Arquivo/linha:** `web/src/app/criador/vitrine/midia-kit/media-kit-editor.tsx:144-149, 203-206`
- **Evidência:** `design/midia-kit.png` define o botão inferior `"Salvar e ver prévia"` e `techspec.md:108` estabelece que o CTA de rascunho leva à próxima etapa (`/criador/vitrine/previa`). A pendência ficou aberta nas reviews `7.0 #3` e `8.0 #3` desde antes da criação da Prévia na V-08.
- **Ação esperada:** Em `draftMode`, exibir `"Salvar e ver prévia"` e navegar para `/criador/vitrine/previa` após salvar; atualizar `evidence/7.0/midia-kit*.png`.

---

## Confirmações Positivas Críticas (Eixos Validados sem Bloqueio)

- **Rastreabilidade de requisitos e domínio:** RF-01..RF-08 e RN-01/07/10/30..48 integralmente atendidos; todos os 31 códigos de erro do `api-contract.yaml` existem 1:1.
- **Proteção do mínimo em vitrine publicada (V-10) e concorrência:** todas as 10 mutações passam por `ValidatePublishedMinimum` sob trava `SELECT ... FOR UPDATE` (`CreatorsUnitOfWork.LockShowcaseAsync`), impedindo qualquer estado inconsistente em edições/publicação/pausa simultâneas.
- **Eventos no outbox (`vitrine.*`):** os 5 eventos (`publicada`, `pausada`, `atualizada`, `rede_alterada`, `foto_substituida`) são emitidos na mesma transação do agregado, registrados no `IntegrationEventRegistry` do Worker e **100% livres de dados pessoais** (apenas UUIDs, nome da rede e chaves S3 opacas).
- **Autorização e isolamento entre contas:** anunciante/admin recebem `403 CREATORS_FORBIDDEN`; conta suspensa recebe `ACCOUNTS_ACCOUNT_SUSPENDED`; termos pendentes bloqueados; e-mail não confirmado pode montar rascunho mas é barrado ao publicar (`ACCOUNTS_EMAIL_NOT_CONFIRMED`); pacote de outra conta devolve `404 CREATORS_PACKAGE_NOT_FOUND` idêntico a inexistente; `applyShowcasePhoto` deriva chaves só no servidor via `uploadId` da própria vitrine (sem path traversal/roubo de chave).
- **Foto (ADR-005):** leitura S3, processamento SkiaSharp (com orientação EXIF, remoção de metadados e re-encode WebP) e escrita do objeto final ocorrem **fora** de transação de banco; `PhotoAttempt` persistido antes do `WriteAsync`; limpeza diária e fila de exclusão no Worker protegem sempre a foto ativa; URL assinada usa `Storage__PublicEndpoint`; zero URLs assinadas em logs/traces (`SensitiveQuery.cs`, `web/src/tracing.ts`).
- **Deploy e Migrations sobre CAP-001:** `deploy/docker-compose.deploy.yml` e `deploy/.env.deploy.example` exigem todas as 6 `Storage__*` em `api` e `worker`; `ValidateOnStart` falha rápido no boot sem elas; `influeconnect-migrator:ci` atualiza banco CAP-001 populado (27 estados, 5.571 municípios) adicionando 18 nichos de forma idempotente; imagem `influeconnect-api:ci` processou PNG real via `libSkiaSharp.so` (`NoDependencies`) com sucesso.

---

## Recomendações Não Bloqueantes (10 grupos — inclui triagem de `1.0` a `10.0`)

Das 31 recomendações distintas das reviews `1.0`–`10.0`, **4 foram resolvidas** (`2.0 #3`, `8.0 #1`, `9.0 #3`, `9.0 #4`), **1 parcialmente** (`2.0 #1`), **3 foram promovidas a bloqueante** no conjunto (`6.0 #3` → B-04; `7.0 #3`/`8.0 #3` → B-08; `6.0 #1` parte 50 MP → B-01) e **23 permanecem não bloqueantes**, agrupadas abaixo com os demais achados da revisão full:

1. **[Alta, pré-merge R2] Prefixo de foto processada (`6.0 #2`):** `PhotoAttempt.cs:9` grava em `photos/{UploadId:N}/{Id:N}.webp` em vez de `creators/photos/...` (`techspec.md:397`, ADR-005). Mais barato alinhar antes do primeiro upload real na homologação.
2. **[Média · Segurança] Ordem `AccountGate` vs `UseRateLimiter`:** `src/InflueConnect.Api/Extensions/PipelineExtensions.cs:14-17` executa `UseRateLimiter()` antes de `AccountGate`, permitindo que contas suspensas, termos pendentes ou JWTs revogados consumam a cota por conta antes de serem barrados.
3. **[Média · Storage] Leitura por stream em `S3ObjectStorage.ReadAsync`:** `src/InflueConnect.Infra.Storage/S3ObjectStorage.cs:46-49` dimensiona o buffer por `response.ContentLength`; ler o stream em loop até `byteLimit` evita retornar `byte[0]` em respostas chunked (`ContentLength == -1`).
4. **[Média · Contrato HTTP] `packageId` inválido sem `problem+json`:** `ShowcasePackageEndpoints.cs:27-33` usa `{packageId:guid}`, devolvendo `404` vazio para UUID malformado em vez de `problem+json` com `code`.
5. **[Média · Arquitetura/Testes] ArchUnit de `Infra.Storage` e `WorkerHostStartupTest` (`6.0 #4`):** adicionar teste em `LayerDependencyTest.cs` garantindo que `InflueConnect.Infra.Storage` não dependa de módulos/hosts; ampliar `WorkerHostStartupTest.cs:56-66` para verificar `ShowcasePhotoReplaced`, `ShowcasePublished`, `ShowcasePaused`, `ShowcaseUpdated`, `PhotoDeletionQueue` e `PhotoCleanupWorker`.
6. **[Média · Web Cache] `revalidatePath` entre etapas (`3.0 #3`, `4.0 #1`, `5.0 #3`):** revalidar `networksPath`, `packagesPath`, `positioningPath` e `previewPath` nas respectivas server actions para evitar dados obsoletos no Router Cache do Next.js.
7. **[Média · A11y/UX web]** Setas `ArrowDown`/`ArrowUp` no menu de pacotes (`showcase-package-list.tsx:155-162`, `techspec.md:112`); guarda de alterações não salvas no botão `←` de `WorkEditor` (`media-kit-editor.tsx:152-155`); focus trap `Tab` em `unsaved-showcase-dialog.tsx:52` e `[tabindex]:not([tabindex="-1"])` em `showcase-dialog.tsx:22` (`10.0 #3`); `role="alert"` em erros de perfil/redes (`2.0 #2`, `3.0 #1`); opção de `"Sair"` da conta acessível a partir do painel da vitrine.
8. **[Baixa · Visual/Copy e Evidências]** Re-capturar evidências desatualizadas (`evidence/1.0`, `2.0`, `5.0`, `7.0`, `8.0`); exibir `"Você pode pausar ou mudar quando quiser."` acima de `"Publicar vitrine"` na prévia em rascunho (`design/previa.png`); ajustes finos de copy/estilo (`1.0 #1`, `5.0 #1`, `7.0 #1`, `7.0 #2`, `9.0 #2`, formatação `"18 a 34 anos"` na prévia, ícone `!` em `photoError`, subtítulo de pacotes em rascunho, sublinhado em `"Corrigir seguidores"`, mapeamento explícito de `CREATORS_FORBIDDEN` em `photo-actions.ts`/`pacotes/actions.ts`).
9. **[Baixa · Deploy/Operação]** Passar `-r linux-x64` (ou limpar runtimes não-Linux) no publish Docker de API/Worker para evitar ~450 MB de binários/PDBs Windows/macOS do SkiaSharp; logar tipo/código de erro S3 (sem URL/credencial) em `PhotoCleanupWorker.cs:33`/`S3ObjectStorage.cs`; remover resquício `R2_BUCKET_FILES=` em `.env.example:36`; manter exclusão de `**/Migrations/**` e `**/*.g.cs` confirmada no SonarCloud; avaliar registro de span S3 sem query (`6.0 #5`).
10. **[Baixa · Cobertura e Manutenção]** Itens remanescentes das reviews `1.0`–`10.0` (`1.0 #2`, `2.0 #1`, `3.0 #2`, `4.0 #2`, `5.0 #2`, `6.0 #1` imagem animada, `7.0 #4`, `8.0 #2`, `9.0 #1`, `10.0 #1`, `10.0 #2`) e mover `outputReader.ReadAsync` para após o commit em `SaveShowcaseMediaKit.cs:28` + validação de formato de `CreatePhotoUpload`/`ApplyPhoto` para fora do endpoint (`ShowcasePhotoEndpoints.cs:37-40`).
