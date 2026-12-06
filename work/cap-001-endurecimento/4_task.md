---
status: in_progress
task_kind: vertical
blocked_by: []
gate: 'dotnet test --project tests/InflueConnect.IntegrationTests --filter-trait "Integration=Observability - Privacy" --minimum-expected-tests 2'
gate_expect: "2 testes de integração passam (exit 0); menos que 2 → exit 9; nenhum → exit 8"
---

# 4.0 Canal do titular e privacidade dos registros

**Fatia:** H-4 · **Cobre:** RF-19, RN-22 · **Spec:** `techspec.md#h-4` · **ADR:** ADR-003, ADR-004

## Comportamento

- **Rodapé** em todas as páginas da web: "Privacidade e dados pessoais: contato@tasso.dev.br", com
  link para os termos, seguindo o `DESIGN.md`.
- **Termos:** o texto da versão `2026-12-01`, que é provisória, passa a citar o canal **sem criar
  versão nova** (TD-H4), então nenhum aceite é exigido de novo.
- **Sentry:** o `ScrubRequest` remove `Authorization`, `Cookie` e `Referer` em qualquer grafia do nome
  do cabeçalho (por exemplo `authorization` ou `COOKIE`).
- **Logs da web:** `/admin` entra na lista de rotas sem registro de URL em `web/next.config.ts`.

## Fora do escopo desta task

Exclusão e exportação de conta pelo titular (PRD próprio antes do lançamento).

## Decisões fechadas

- DP-08: o canal é `contato@tasso.dev.br` enquanto o domínio temporário estiver em uso.
- TD-H4: sem nova versão vigente dos termos.

## Modificar / Referenciar

- **modificar:** `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs`
- **modificar:** `web/src/app/layout.tsx`, `web/src/app/termos/[versao]/page.tsx`, `web/next.config.ts`
- **ref:** `DESIGN.md` e `PRODUCT.md` (design system)

## Verificações do projeto

Cada comando roda separadamente; registre o exit code de cada um.

| Componente | Comando | Resultado esperado | Fonte |
|---|---|---|---|
| Backend .NET | `dotnet build InflueConnect.slnx --configuration Debug` | exit 0, 0 warnings | `.github/workflows/ci.yml` job backend |
| Backend .NET | `dotnet test InflueConnect.slnx --configuration Debug` | exit 0, suíte completa | `.github/workflows/ci.yml` job backend |
| Backend .NET | `bash scripts/db/check-pending-migrations.sh` | exit 0 | `.github/workflows/ci.yml` job backend |
| Backend .NET | `BASE_REF=origin/main bash scripts/ci/check-migrations-immutable.sh` | exit 0 | `.github/workflows/ci.yml` job backend (PR) |
| Web Next.js | `npm --prefix web ci --ignore-scripts` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run lint` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run typecheck` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run build` | exit 0 | `.github/workflows/ci.yml` job web |

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `dotnet test --project tests/InflueConnect.IntegrationTests --filter-trait "Integration=Observability - Privacy" --minimum-expected-tests 2`
- [ ] O evento do Sentry não tem `Authorization`, `Cookie` nem `Referer` em nenhuma grafia.
- [ ] Cenário manual: o rodapé mostra o canal em 375 px e 1024 px; os termos citam o canal.
- [ ] `/admin` não aparece nos logs de requisição da web.
