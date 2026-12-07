---
status: in_progress
task_kind: vertical
blocked_by: ["8.0"]
gate: 'dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Publishing" --minimum-expected-tests 12'
gate_expect: "pelo menos 12 testes de ponta a ponta passam (exit 0); menos que 12 selecionados sai com 9; nenhum sai com 8"
---

# 9.0 Criador publica, pausa e republica

**Fatia:** V-09 · **Cobre:** RF-08, RN-31, RN-32, RN-33, RN-35, RN-44, RN-47 · **Spec:** `techspec.md`, seção V-09 · **ADR:** ADR-001

## Comportamento

Com o mínimo completo, o criador publica pelo painel ou pela prévia, e pode pausar e republicar.

- `publishShowcase` confere nesta ordem: e-mail confirmado (`403 ACCOUNTS_EMAIL_NOT_CONFIRMED`), mínimo
  (`CREATORS_SHOWCASE_INCOMPLETE`, com `missing`) e faixa (`CREATORS_FOLLOWERS_OUT_OF_RANGE`).
- Com e-mail pendente, a tela oferece reenviar a confirmação, e o rascunho é mantido.
- Itens que faltam aparecem com acesso direto a cada etapa.
- `pauseShowcase` não perde nada, e a vitrine continua editável. Em rascunho, responde `CREATORS_SHOWCASE_NOT_PUBLISHED`.
- Publicar o que já está publicado e pausar o que já está pausado não mudam nada nem geram evento.
- A primeira publicação é registrada uma vez só; a última, a cada publicação.
- `vitrine.publicada.v1`, `vitrine.pausada.v1` e `vitrine.atualizada.v1` (etapa salva com a vitrine publicada) são
  gravados com a mudança, só com identificadores.
- Suspender e reativar a conta devolve a vitrine na mesma situação.
- O painel escolhe título, aviso e ação principal conforme a situação. Com a vitrine publicada ou pausada, o botão das
  etapas passa a ser "Salvar" e volta ao painel.
- A confirmação diz com clareza que **anunciantes ainda não veem as vitrines**.

## Fora do escopo desta task

Recusas para não quebrar o mínimo de uma vitrine publicada (10.0).

## Decisões fechadas

- A confirmação de e-mail vem da fachada `IAccountsModuleContract`, e não de leitura de tabela do `Accounts`.
- TD-03: sem consumir eventos de suspensão.

## Modificar / Referenciar

- **modificar:** `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs`
- **modificar:** painel, prévia e etapas criados nas tasks anteriores
- **ref:** `src/Modules/Accounts/InflueConnect.Accounts.Contracts/IAccountsModuleContract.cs`; `web/src/app/email-confirmation-banner.tsx`; `api-contract.yaml` (`publishShowcase`, `pauseShowcase`)

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Painel por situação | `design/painel-pronta.png` (65:1376), `design/painel-itens-faltando.png` (55:685), `design/painel-email-pendente.png` (55:736), `design/painel-publicada.png` (55:833), `design/painel-pausada-pelo-criador.png` (55:1591) | 390px | Uma conta em cada situação |
| Confirmação e pausa | `design/publicada-confirmacao.png` (55:808), `design/pausar-dialogo.png` (55:900) | 390px | Publicar; pausar |
| Prévia e perfil com vitrine publicada | `design/previa-publicada.png` (65:1675), `design/perfil-vitrine-publicada.png` (65:1412) | 390px | Vitrine publicada |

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

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.EndToEndTests --filter-trait "EndToEnd=Creators - Publishing" --minimum-expected-tests 12`
- [ ] Cada item de `missing`, e-mail pendente e faixa têm teste; repetir a ação não gera evento.
- [ ] Teste da jornada inteira pela API: começar, completar (com foto) e publicar.
- [ ] Suspender e reativar devolve a mesma situação.
- [ ] Cenário no navegador: publicar, ver a confirmação, pausar e republicar.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
