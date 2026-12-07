---
status: in_progress
task_kind: vertical
blocked_by: ["2.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Photo" --minimum-expected-tests 14'
gate_expect: "pelo menos 14 testes de ponta a ponta passam (exit 0); menos que 14 selecionados sai com 9; nenhum sai com 8"
---

# 6.0 Criador envia e enquadra a foto

**Fatia:** V-06 · **Cobre:** RF-02 (foto) · **Spec:** `techspec.md`, seção V-06 · **ADR:** ADR-004, ADR-005

## Comportamento

Na etapa de perfil, o criador escolhe uma foto, ajusta o quadrado e confirma. São três passos: `createPhotoUpload`
autoriza, o navegador envia com `PUT` direto ao armazenamento e `applyShowcasePhoto` confere e aplica.

- **Autorização:** tipo e tamanho declarados fora do limite são recusados (`CREATORS_PHOTO_FORMAT_NOT_SUPPORTED`,
  `CREATORS_PHOTO_TOO_LARGE`). Vale 10 minutos e uma vez. Mais de 10 por minuto na mesma conta responde
  `429 CREATORS_TOO_MANY_REQUESTS` com `Retry-After`.
- **Aplicação:** vale o **conteúdo real** do arquivo, e não o que foi declarado. Formato, 5 MB, mínimo de 400 × 400
  (`CREATORS_PHOTO_TOO_SMALL`), teto de 50 megapixels antes de decodificar e recorte (`CREATORS_PHOTO_CROP_INVALID`).
  Envio de outra conta, expirado ou já usado responde `CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE`.
- O resultado é um WebP quadrado novo, de até 1080 × 1080, com a orientação aplicada e **sem nenhum metadado**. O
  quadrado que a pessoa viu é o que fica.
- **Se algo falha, a foto anterior continua.** A troca apaga a antiga pelo Worker.
- **Nenhuma chamada ao armazenamento nem processamento de imagem com transação aberta.** Salvar outra etapa não
  espera uma foto lenta. Duas aplicações simultâneas do mesmo envio deixam só uma vencer.
- Uma queda entre gravar o arquivo e confirmar não deixa foto sem dono: a limpeza diária do Worker a apaga, sem tocar
  na foto atual.
- O bucket é privado. A foto chega ao navegador por URL assinada de 1 hora, exibida sem o otimizador do Next.js.
- A tela confere antes de enviar, mostra o progresso, oferece "Tentar de novo" e permite ajustar pelo teclado.
- URL assinada e chaves de acesso não aparecem em log, trace ou erro.

O Compose local e os testes usam MinIO, com CORS e expiração de `uploads/` configurados por um serviço de
inicialização. `Storage__*` passa a ser obrigatória na API e no Worker, com validação na inicialização.

## Fora do escopo desta task

Criar o bucket do R2 da homologação, que é do dono do projeto e bloqueia só o merge da capacidade.

## Decisões fechadas

- ADR-005; TD-05 (SkiaSharp) e TD-06 (processamento na requisição, no máximo 2 simultâneos). Ordem das operações em `techspec.md`, V-06.
- **Incerto:** se o R2 aceita `Content-Length` assinado. Confira na documentação e use se aceitar.
- Fotos de teste são geradas no próprio teste. Nenhuma foto de pessoa no repositório.
- Altera cliente de rede e composição: exige teste do adaptador real contra o MinIO, da partida real da API e do Worker (inclusive configuração inválida) e do processamento de uma foto **dentro da imagem Docker publicada**.

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Api/Extensions/RateLimitingExtensions.cs` (política por conta e `code` da rota)
- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`, `src/InflueConnect.Worker/Program.cs`
- **modificar:** `Directory.Packages.props`, `InflueConnect.slnx`, `tests/InflueConnect.ArchitectureTests/ProjectArchitecture.cs`
- **modificar:** `docker-compose.yml`, `.env.example`, `deploy/docker-compose.deploy.yml`, `deploy/.env.deploy.example`, `.github/workflows/ci.yml` (placeholders), `docs/foundation/plataforma.md` (CORS e ciclo de vida)
- **ref:** `docs/adr/adr-005.md`; `tests/InflueConnect.IntegrationTests/Worker/WorkerHostStartupTest.cs` e `StartupFailureRecorder.cs` (teste de falha de inicialização sem corrida); `src/InflueConnect.Worker/Outbox/OutboxCleanupWorker.cs`; `scripts/backup/test-backup-restore.sh` (imagem do MinIO)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Ajustar foto | `design/perfil-ajustar-foto.png` (54:225) | 390px | Foto válida escolhida |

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
| Docker | `docker compose config --quiet` | exit 0 | `.github/workflows/ci.yml` job docker |
| Deploy | `docker compose -f deploy/docker-compose.deploy.yml --profile migrate config --quiet`, com os placeholders do job docker do CI no ambiente | exit 0; sem uma `Storage__*` obrigatória, falha com mensagem explícita | `.github/workflows/ci.yml` job docker |
| Docker | `docker build -f src/InflueConnect.Api/Dockerfile .` e `docker build -f src/InflueConnect.Worker/Dockerfile .` | exit 0 | `.github/workflows/ci.yml` job docker |

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Photo" --minimum-expected-tests 14`
- [ ] JPG, PNG e WebP válidos passam; texto renomeado, arquivo maior que o declarado e 399 × 400 são recusados com a foto anterior intacta.
- [ ] Foto com orientação EXIF 6 é recortada no lugar certo, e foto com GPS sai sem EXIF nem XMP.
- [ ] Envio alheio, expirado, repetido e simultâneo se comportam como descrito.
- [ ] Foto antiga apagada pelo Worker; objeto não confirmado apagado pela limpeza.
- [ ] Nenhum log contém URL assinada.
- [ ] Cenário no Compose, pelo navegador: foto de celular na vertical, enviada, enquadrada e trocada.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
