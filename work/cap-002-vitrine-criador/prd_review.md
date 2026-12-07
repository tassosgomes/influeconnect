# Revisão Full — CAP-002 Vitrine do criador (`work/cap-002-vitrine-criador`)

Run: run.WC7LLUhM
Tentativa: 2/3
Branch: `feat/cap-002-vitrine-criador`
`base_ref`: `74e79074324af28eccc675cd3daa3b25b3f49e5c`
`target_ref`: `origin/main` (já contido no HEAD; a base não avançou desde a 1ª full)
`validated_commit`: `7f209d814dc98757aacdc0d10050c3ef41633d2c`
`validated_tree`: `33c2941ae2728cdb6222e8f6de6fc7b687a1caf5`
Full anterior: run.R6u87bm0 (reprovada, 8 bloqueantes, `validated_commit` `fb29032921119fcd006aa8b6a86fe4034e1a4cff`).
Estabilidade: confirmada. `HEAD`, `HEAD^{tree}` e `git status --porcelain` iguais ao início e ao fim (só `M work/cap-002-vitrine-criador/run-state.json`, estado do coordinator). Worktree temporário do sensor removido.

## Veredito

**FULL VALIDATION APROVADA** — 0 bloqueantes; 8 de 8 bloqueantes da 1ª full resolvidos; 12 recomendações não bloqueantes (9 grupos remanescentes da 1ª full + 3 observações novas).

## Matriz de verificação

Fonte: `.github/workflows/ci.yml` (`backend`, `web`, `contracts`, `docker`; `publish-images` e `deploy-homolog` só rodam em push na main com `DEPLOY_ENABLED`). `.github/`, `Directory.Build.*`, `global.json`, `contracts/`, compose e migrations não mudaram desde `fb29032`, então não havia item compartilhado a forçar a matriz inteira. Backend, web, contrato e Docker tiveram arquivos alterados e foram reexecutados por completo.

| Componente | Passos obrigatórios | Comando | Resultado | Exit | Origem |
|---|---|---|---|---|---|
| Backend (.NET 10) | tool restore, restore, build, test | `dotnet tool restore && dotnet restore InflueConnect.slnx && dotnet build InflueConnect.slnx --no-restore -c Debug && dotnet test InflueConnect.slnx --no-build -c Debug` | build 0 avisos/0 erros; 510/510 testes (Unit, Architecture, Integration, EndToEnd), 0 falhas, 0 ignorados | 0 | esta run |
| Backend, migrations | pendências EF + imutabilidade | `bash scripts/db/check-pending-migrations.sh`; `BASE_REF=74e7907… bash scripts/ci/check-migrations-immutable.sh` | 9 DbContexts sem pendência; nenhuma migration da base alterada | 0 / 0 | esta run |
| Web (Next.js) | `npm ci --ignore-scripts`, lint, typecheck, test, build | `cd web && npm ci --ignore-scripts && npm run lint && npm run typecheck && npm test && npm run build` | lint e typecheck sem erros; 39/39 testes; build ok | 0 | esta run |
| Contrato OpenAPI | Spectral | `npx --yes @stoplight/spectral-cli lint 'work/**/api-contract.yaml' --ruleset .claude/skills/tsg-flow-contract-creator/rulesets/openapi.yaml --fail-severity=error` | 0 erros; 1 aviso preexistente da CAP-001 (`tsg-collection-pagination-params`) | 0 | esta run |
| Docker e Compose | validação local, deploy e proxy; build de 4 imagens | `docker compose config --quiet`; compose deploy (`--profile migrate`) e proxy com as variáveis do CI; `docker build` de `api`, `worker`, `web`, `migrator` com os Dockerfiles do CI | compose válido; 4 imagens construídas | 0 | esta run |
| Smoke de deploy sobre banco CAP-001 (extra, fora do CI) | migração 2× idempotente, boot `Staging`, PNG com EXIF em `libSkiaSharp`, fail-fast sem `Storage__*` | smoke da full anterior | **reaproveitada**: nenhum Dockerfile, compose, migration, pacote nativo ou configuração `Storage__*` mudou desde `fb29032`; as imagens foram reconstruídas e passam no build | 0 | run.R6u87bm0 @ `fb29032` |
| `publish-images`, `deploy-homolog` | GHCR e SSH na VPS | — | **não reproduzível** (proibido acessar homologação/R2) | — | — |
| SonarCloud (`<= 3%` de duplicação) | scanner remoto | — | **não reproduzível**; verificado por análise do diff: a tabela de 833 linhas virou 77 linhas (74% licença Unicode, o restante decodificador), sem novo bloco repetitivo | — | — |

Ryuk: não interferiu; nenhuma execução precisou de `TESTCONTAINERS_RYUK_DISABLED`.
Nota de ambiente: o `dotnet restore` do worktree temporário falhou com NU1900 (a API de vulnerabilidades do NuGet estava inacessível). Refiz o restore **só no worktree temporário** com `-p:NuGetAudit=false`. O gate da árvore real rodou sem esse parâmetro e passou.

## Resolução dos 8 bloqueantes anteriores

| ID | Situação | Evidência |
|---|---|---|
| B-01 (limite de 50 MP, mutante V-06b) | **Resolvido** | Teste E2E `pixel-bomb` (PNG 1 bit 8000×7000, poucos KB) espera `422 CREATORS_PHOTO_TOO_LARGE` e foto anterior preservada. Com o teto trocado por `long.MaxValue`, o teste falha (200 em vez de 422): mutante **morto** |
| B-02 (duplicação de `grapheme-properties.mts`) | **Resolvido** | Tabela codificada em base64/varint (77 linhas). `Uint32Array` decodificado idêntico ao do `fb29032` (2499 valores, comparação elemento a elemento); testes de grafemas passam |
| B-03 (`crop` fora do contrato e sem rate limit) | **Resolvido** | `crop.x<0`, `y<0` ou `size<1` devolve 400 antes de ler o storage; `size<400` devolve 422 `CREATORS_PHOTO_CROP_INVALID` antes da leitura; `PUT /photo` tem política por conta `Creators.PhotoApplications` (10/min, 429 com `Retry-After`); erro definitivo de arquivo (`Unsupported`, `TooLarge`, `TooSmall`) consome o `uploadId`. Contrato 1.0.1 documenta o 429; `contracts.md` v1.1 e `api-contract.md` alinhados |
| B-04 (`Cache-Control` ausente) | **Resolvido** | `private, no-store` em toda resposta de sucesso de `ShowcaseResponse` (start, get, profile, photo, networks, positioning, media-kit, publish, pause); o teste cobre cada rota |
| B-05 (contadores da TechSpec) | **Resolvido** | `CreatorsTelemetry` com `photo_uploads{stage,result}`, `showcases_published{kind=first\|republish}`, `showcases_paused{reason=creator\|followers_out_of_range}`; a pausa por faixa em `SaveShowcaseNetworks` é registrada depois do commit. Tags de baixa cardinalidade, sem PII |
| B-06 (saída sem salvar em Pacote) | **Resolvido** | `UnsavedShowcaseDialog` com `dirty` em `ShowcasePackageForm`; testes cobrem novo, edição e salvamento em curso |
| B-07 (seletor de foto em rascunho/pausada) | **Resolvido** | `photoPicker` único para todos os estados (avatar circular de 96 px e botão pill). `evidence/2.0/perfil.png` (rascunho) confere com `design/perfil.png` |
| B-08 (CTA do Mídia kit) | **Resolvido** | Rascunho exibe "Salvar e ver prévia" e navega para `/criador/vitrine/previa`; `evidence/7.0/midia-kit.png` confere com `design/midia-kit.png` |

Interações das correções: nenhuma regressão encontrada. O prefixo `creators/photos/` (recomendação 1 anterior) foi aplicado e testado. Duas políticas de rate limit com a mesma chave de conta têm limitadores independentes por política. `R2_BUCKET_FILES` saiu do `.env.example`.

Conferência visual: feita sobre as capturas do implementer (`evidence/2.0/perfil.png`, `evidence/7.0/midia-kit.png`) contra `design/`, sem divergência de estrutura, texto ou estado e sem transbordo. As demais telas não mudaram desde a 1ª full e não foram reconferidas.

## Sensor de discriminação

Worktree temporário isolado (`git worktree add --detach`), uma mutação por vez (suítes de E2E compartilham containers). Linha de base registrada antes e confirmada depois.

| Mutação | Arquivo | Critério | Suíte | Resultado |
|---|---|---|---|---|
| V-06b `> MaximumPixels` → `> long.MaxValue` | `ShowcasePhotoProcessor.cs:37` | RF-02 / ADR-005, 50 MP | `EndToEnd=Creators - Photo` | **Morto** (`pixel-bomb`) |
| `Crop.Size < 1` → `< 0` só no endpoint | `ShowcasePhotoEndpoints.cs:58` | B-03, `400` para crop inválido | idem | Sobreviveu: **equivalente** (o caso de uso repete a guarda e devolve o mesmo 400) |
| Mesma troca no endpoint e no caso de uso | `ShowcasePhotoEndpoints.cs`, `ApplyShowcasePhoto.cs` | B-03 | idem | **Morto** |
| `crop.X < 0` → `< -5` nas duas guardas | idem | B-03 | idem | **Morto** |
| Remove `RequireRateLimiting(PhotoApplicationsPolicy)` | `ShowcasePhotoEndpoints.cs` | B-03, 429 | idem | **Morto** |
| `Crop.Size < MinimumSide` → `< 2` (verificação antes do storage) | `ApplyShowcasePhoto.cs` | B-03, 422 antes de ler o storage | idem | **Morto**. A 1ª tentativa (`if (false)`) não compilou (CS0162) e foi descartada |
| Remove `ConsumeFailedUploadAsync` | `ApplyShowcasePhoto.cs` | B-03, `uploadId` consumido | idem | **Morto** |
| Remove `Cache-Control` em `ToShowcaseResult` | `ShowcaseEndpoints.cs` | B-04 | idem | **Morto** |
| `isFirstPublication = true` | `PublishShowcase.cs` | B-05 `kind` | `EndToEnd=Creators - Publishing` | **Morto** |
| Remove contador da pausa por faixa | `SaveShowcaseNetworks.cs` | B-05 | idem | **Morto** |
| Remove contador de sucesso da foto | `ApplyShowcasePhoto.cs` | B-05 `photo_uploads` | idem | **Morto** |
| `reason` da pausa do criador trocado | `PauseShowcase.cs` | B-05 | idem | **Morto** |
| Prefixo `creators/photos/` → `photos/` | `PhotoAttempt.cs` | ADR-005 | `Unit=Creators - Photo` | **Morto** |
| Remove `UnsavedShowcaseDialog` | `showcase-package-form.tsx` | B-06 | `node --test` do arquivo | **Morto** (3 falhas) |
| Avatar `96` → `72` | `showcase-profile-form.tsx` | B-07 | idem | **Morto** (3 falhas) |
| CTA sem navegação à prévia | `media-kit-editor.tsx` | B-08 | idem | **Morto** |
| `previousEnd = end` → `start` | `grapheme-properties.mts` | B-02 | testes de perfil | **Morto** (11 falhas) |

Os arquivos mutados em V-01 e V-09 mudaram desde `fb29032`, então repeti as duas:

| Mutação | Arquivo | Critério | Suíte | Resultado |
|---|---|---|---|---|
| V-01 `Error.Conflict(` → `Error.Validation(` | `StartShowcase.cs:20` | RN-30 `409 CREATORS_SHOWCASE_ALREADY_EXISTS` | `EndToEnd=Creators - Showcase` | **Morto** |
| V-09 `EmailConfirmed != true` → `== null` | `PublishShowcase.cs:15` | RN-10 `ACCOUNTS_EMAIL_NOT_CONFIRMED` | `EndToEnd=Creators - Publishing` | **Morto** |

As demais mutações da 1ª full (V-02 a V-05, V-06a, V-07, V-08, V-10) mutam arquivos que não mudaram desde `fb29032` (domínio de `Showcase`, `ContactFreeText`, `ShowcasePositioning`, `ShowcaseWork`, `ShowcasePhotoProcessor`, `preview.ts`). A evidência foi **reaproveitada** de run.R6u87bm0 @ `fb29032` (todas mortas). Mutantes sobreviventes que não sejam equivalentes: **0**.

## Bloqueantes

Nenhum.

## Recomendações não bloqueantes (12)

Grupos remanescentes da 1ª full, sem evidência nova que os promova:

1. **Segurança:** `UseRateLimiter()` roda antes de `AccountGate` (`PipelineExtensions.cs:14-17`); contas suspensas ou com termos pendentes consomem cota. Vale também para o novo limite de `PUT /photo`.
2. **Storage:** `S3ObjectStorage.ReadAsync` dimensiona o buffer por `ContentLength`; ler em loop até `byteLimit` cobre resposta chunked.
3. **Contrato HTTP:** `packageId` inválido devolve 404 vazio, sem `problem+json`.
4. **Arquitetura e testes:** ArchUnit para `Infra.Storage`; ampliar `WorkerHostStartupTest`.
5. **Web, cache:** `revalidatePath` entre etapas.
6. **A11y/UX web:** setas no menu de pacotes, guarda de alteração no botão `←` do `WorkEditor`, focus trap nos diálogos, `role="alert"` em erros de perfil/redes.
7. **Visual e copy:** recapturar evidências antigas (`1.0`, `5.0`, `8.0`); texto "Você pode pausar ou mudar quando quiser." na prévia em rascunho; ajustes finos de copy.
8. **Deploy/operação:** publicar com `-r linux-x64` para evitar ~450 MB de binários não Linux do SkiaSharp; logar tipo/código de erro S3 sem URL.
9. **Cobertura e manutenção:** itens remanescentes das reviews `1.0` a `10.0`; mover `outputReader.ReadAsync` para depois do commit em `SaveShowcaseMediaKit.cs`.

Observações novas:

10. **Guarda duplicada de `crop`:** a validação de `x/y/size` existe no endpoint e no caso de uso. Defesa em profundidade aceitável; escolher uma só dono simplificaria. Gatilho: a próxima mudança de regra de crop.
11. **`GET /showcases/me` com erro:** a resposta de erro deixou de levar `Cache-Control: no-store` (antes levava). É `problem+json` sem URL assinada; não sensível.
12. **SonarCloud:** o gate remoto não pôde ser executado; confirmar `<= 3%` na PR.

## Duração

Gate completo e sensor em uma sessão; o build do worktree temporário atrasou cerca de 9 minutos por falha de rede do NuGet (ver nota de ambiente).
