---
status: pending
task_kind: vertical
blocked_by: ["4.0", "5.0", "6.0", "7.0"]
gate: 'npm --prefix web test -- src/app/criador/vitrine/previa/preview.test.ts'
gate_expect: "pelo menos 6 testes passam (exit 0); arquivo inexistente sai com 1"
---

# 8.0 Criador vê a prévia

**Fatia:** V-08 · **Cobre:** RF-07, RN-30, RN-37, RN-41 · **Spec:** `techspec.md`, seção V-08 · **ADR:** ADR-003

## Comportamento

Em `/criador/vitrine/previa`, o criador vê a vitrine como o anunciante verá, com os dados de `getMyShowcase`.

- Aparecem só os pacotes **ativos**, e seções vazias são omitidas.
- O nicho principal vem primeiro, e as redes, da maior para a menor.
- Seguidores levam a indicação "declarado", sem selo nem verde de conferido. O público traz "Informado pelo criador".
- Cada pacote mostra o preço e que o valor é de referência, combinado direto com o criador.
- Links de trabalho abrem em nova aba, com `rel="noopener noreferrer nofollow"`.
- Com `missing` não vazio, um aviso diz quais partes faltam.
- Sem sessão, vai para `/entrar`. Conta de anunciante vai para a área dela.

A escolha e a ordem do que aparece ficam numa função pura, testada no arquivo do gate. A apresentação é um componente
que recebe a vitrine pronta, sem buscar dados, para a CAP-004 reaproveitar.

## Fora do escopo desta task

Página pública (CAP-004). Publicar a partir da prévia (9.0).

## Decisões fechadas

- A prévia não recalcula porte, faixa nem mínimo: usa o que a API devolve.
- O caminho do arquivo de teste faz parte do gate e não deve mudar.

## Modificar / Referenciar

- **modificar:** painel da vitrine, criado na 1.0 (acesso à prévia)
- **ref:** `DESIGN.md` (Métrica conferida, variante "declarado"); `web/src/app/accounts-api.ts`

## Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Acima de 768px, use a mesma
coluna, centralizada, com largura máxima de 560px.

| Tela / estado | Referência | Largura | Cenário |
|---|---|---|---|
| Prévia | `design/previa.png` (55:564), `design/previa-incompleta.png` (55:1661) | 390px | Rascunho completo; rascunho sem cidade, nicho e pacote |

## Verificações do projeto

Cada comando roda separadamente; registre o exit code de cada um.

| Componente | Comando | Resultado esperado | Fonte |
|---|---|---|---|
| Web Next.js | `npm --prefix web ci --ignore-scripts` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run lint` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run typecheck` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web run build` | exit 0 | `.github/workflows/ci.yml` job web |
| Web Next.js | `npm --prefix web test` | exit 0 (script criado na 2.0) | `.github/workflows/ci.yml` job web |

## Pronto quando

- [ ] Gate focalizado passa (exit 0): `npm --prefix web test -- src/app/criador/vitrine/previa/preview.test.ts`
- [ ] A função pura cobre: pacote pausado fora, seção vazia omitida, ordem de redes e nichos, vitrine incompleta e completa.
- [ ] Cenário no navegador: rascunho completo, rascunho incompleto, sem sessão e com conta de anunciante.
- [ ] As telas da seção Referência visual foram conferidas a 390px contra as imagens.
