---
tsg_artifact: techspec
product: influeconnect
capability: CAP-001
version: 1.0
status: approved
updated: 2026-12-06
sources: work/cap-001-endurecimento/prd.md@1.0, work/cap-001-endurecimento/contracts.md@1.0
---

# TechSpec — CAP-001 endurecimento

> **Escopo:** Full-stack (API `Accounts`, host da API, Worker, web Next.js, proxy Caddy)
> **Modo:** Pipeline + API-First
> **PRD de origem:** `work/cap-001-endurecimento/prd.md` (v1.0)
> **Contratos de integração:** [`contracts.md`](contracts.md). Não há mudança; vale o `api-contract.yaml` 1.0.1 da CAP-001
> **Data:** 2026-12-06
> **Status:** Aprovado (2026-12-06)
> **Handoff:** approved — pode alimentar o Task Creator

**Base de código:** `main` com a CAP-001 integrada (PRs #8 e #10) e a plataforma (PRs #7 e #9). As
decisões herdadas estão em `work/cap-001-cadastro-acesso/techspec.md` (TD-01 a TD-09).

---

## Resumo Executivo

- **Origem real em uma cadeia confiável curta:**
  - O **Caddy** confia só nas faixas do Cloudflare para ler `CF-Connecting-IP` (as mesmas faixas já
    liberadas no firewall da VPS) e repassa a origem real num único `X-Forwarded-For`.
  - A **API** confia só nos proxies da própria plataforma, a rede interna dos containers, e lê um
    salto.
  - A **web** repassa a origem que recebeu quando chama a API pelo servidor.
  - Em desenvolvimento local não existe proxy: vale o endereço da conexão.
- **Fim de acesso aproveitando o que já existe:** a conta já tem `SessionVersion`, que a suspensão
  rotaciona e o gate de conta compara com o token. A redefinição de senha passa a rotacioná-la também.
  A suspensão passa a invalidar os desafios de 2FA abertos.
- **Contador de falhas de 2FA por conta,** no mesmo padrão do contador de login que já existe: em
  memória, coerente com a premissa de instância única.
- **Trade-off principal:** os contadores em memória continuam por instância. Ganha-se simplicidade e
  nenhum serviço novo; perde-se a contagem compartilhada quando houver mais de uma instância, que é
  a mesma premissa da CAP-001.

## Arquitetura da Solução

### Bloco Backend

- **Host da API:** cabeçalhos encaminhados (`X-Forwarded-For`) antes de qualquer middleware que leia
  a origem.
  - Proxies confiáveis vêm de configuração (`Network__TrustedProxies`, lista de CIDR), com padrão
    vazio, o que significa não confiar em ninguém.
  - Limite de um salto.
  - Ordem do pipeline: cabeçalhos encaminhados → autenticação → **rate limiter → gate de conta**
    (RN-21; hoje o gate vem antes).
  - A partição do limite (`RateLimitingExtensions`) passa a usar a origem já resolvida.
- **`Accounts`:**
  - `ResetPassword` rotaciona `SessionVersion` além de revogar os tokens de renovação (RN-17).
  - `SuspendAccount` invalida os `MfaChallenge` abertos da conta (RN-18).
  - `VerifyMfa` e `LoginIssuer` consultam e alimentam um contador de falhas **por conta de
    administrador** (10 falhas em 15 min levam a bloqueio de 15 min; zerado no sucesso). O bloqueio
    responde `429` com `Retry-After` no `login` (RN-19).
  - `GoogleLogin` checa a suspensão antes de ligar o Google ou confirmar o e-mail (RN-20).
  - A rota `GET /admin/accounts/{accountId}` recebe o identificador como texto e responde
    `404 ACCOUNTS_NOT_FOUND` quando ele não é UUID. A `MapFallback` vazia do grupo admin deixa de
    responder 404 sem corpo.
  - O `IMemoryCache` do módulo ganha limite de tamanho.
- **Worker:** o cliente HTTP do Resend ganha o handler de resiliência padrão do time (timeout e nova
  tentativa limitada), como já acontece no cliente do Google. A chave de idempotência por evento que
  já existe torna a nova tentativa segura (RF-16).
- **Observabilidade:** o `ScrubRequest` do Sentry remove `Authorization`, `Cookie` e `Referer`
  independentemente de maiúsculas e minúsculas no nome do cabeçalho.

### Bloco Frontend

- **Repasse da origem:** as chamadas da web à API pelo servidor copiam o `X-Forwarded-For` recebido.
  Quando ele não existe, como em desenvolvimento local, não enviam o cabeçalho.
- **Cookie de sessão:** a leitura valida o tamanho mínimo (IV + tag) e fixa o tamanho da tag de
  autenticação antes de decifrar. Cookie inválido é descartado, sem erro 500.
- **401 apaga o cookie:** quando a API responde `401` numa página logada ou numa ação, a web apaga o
  cookie antes de redirecionar para `/entrar`. Isso vale para o proxy de renovação, a área logada e
  as ações de perfil e de administração.
- **Desafio de 2FA pendente:** ao gravar um novo desafio, a web remove o anterior da memória.
- **Rodapé** em todas as páginas com o canal do titular `contato@tasso.dev.br` e link para os termos.
  O texto dos termos (versão `2026-12-01`, provisória) passa a citar o canal. Isso não muda a versão
  vigente: é texto provisório antes da OD8, e o aceite já registrado continua válido.
- **Logs da web:** `/admin` entra na lista de rotas sem registro de URL.

### Proxy (Caddy)

- Configuração global com proxies confiáveis iguais às faixas do Cloudflare e cabeçalho de origem
  `CF-Connecting-IP`.
- `X-Forwarded-For` enviado aos upstreams com a origem resolvida, substituindo o valor recebido em
  vez de acrescentar.
- O `header_up X-Real-IP` atual continua por compatibilidade.

#### Referência visual

Sem referência visual aprovada. O rodapé segue o design system existente (`DESIGN.md`).

---

## Mapa de Fatias Verticais

### H-1: Limite pela origem real, antes da checagem de conta

- **Cobre:** RF-10, RF-11, RN-16, RN-21.
- **Entrada / gatilho:** requisições às rotas públicas e autenticadas, diretas ou repassadas pela web.
- **Processamento:**
  - Cabeçalhos encaminhados só a partir dos proxies confiáveis.
  - O limitador particiona pela origem resolvida.
  - O rate limiter roda antes do gate de conta.
  - A web repassa o `X-Forwarded-For`.
  - O Caddy resolve a origem a partir do Cloudflare.
- **Saída observável:**
  - Duas origens atrás do mesmo proxy têm contadores separados.
  - Um cabeçalho forjado vindo de fora da cadeia é ignorado.
  - O `429` numa rota autenticada não consulta a conta.
- **Evidência / checkpoint:**
  - Testes de ponta a ponta: origens diferentes com proxy confiável simulado; cabeçalho forjado sem
    proxy confiável; ordem limiter → gate, verificada por uma conta que não é consultada.
  - `caddy validate` com certificado descartável.
- **Bloqueado por:** Nenhum.

### H-2: Fim de acesso e segundo fator por conta

- **Cobre:** RF-12, RF-13, RF-14, RF-15, RN-17 a RN-20.
- **Entrada / gatilho:** `resetPassword`, `suspendAccount`, `login`/`verifyMfa` do admin,
  `googleLogin`.
- **Processamento:**
  - Rotação de `SessionVersion` na redefinição.
  - Invalidação dos desafios na suspensão.
  - Contador de 2FA por conta.
  - Checagem de suspensão no começo do `googleLogin`.
- **Saída observável:**
  - Token de acesso anterior à redefinição recebe `401`.
  - O desafio aberto de uma conta suspensa responde `422`.
  - A 11ª falha somada entre desafios bloqueia o login admin com `429` e `Retry-After`.
  - Um acerto zera o contador.
  - Uma conta suspensa não fica com o Google ligado nem com o e-mail confirmado depois do
    `googleLogin`.
- **Evidência / checkpoint:** testes de ponta a ponta para cada saída acima, com `TimeProvider`
  falso para a janela do contador.
- **Bloqueado por:** Nenhum.

### H-3: Robustez de e-mail, sessão web e administração

- **Cobre:** RF-16, RF-17, RF-18.
- **Entrada / gatilho:** envio de e-mail pelo Worker; cookie adulterado; `401` na web;
  `GET /admin/accounts/{texto}`.
- **Processamento:**
  - Resiliência no cliente do Resend.
  - Validação do cookie.
  - Limpeza do cookie em `401`.
  - Limite do cache.
  - Recusa de ID que não é UUID.
- **Saída observável:**
  - Resend lento interrompe o envio, a mensagem volta para nova tentativa e outro evento é
    processado em seguida.
  - Cookie inválido leva a `/entrar` sem erro 500.
  - Um `401` apaga o cookie.
  - ID que não é UUID responde `404 ACCOUNTS_NOT_FOUND` em `problem+json`.
- **Evidência / checkpoint:**
  - Teste de integração do adaptador real do Resend com `HttpMessageHandler` controlado (atraso
    acima do timeout).
  - Teste de ponta a ponta do 404.
  - Cenário manual na web para cookie adulterado e `401`: não há runner de testes da web.
- **Bloqueado por:** Nenhum.

### H-4: Canal do titular e privacidade dos registros

- **Cobre:** RF-19, RN-22.
- **Entrada / gatilho:** qualquer página da web; erro enviado ao Sentry; requisições a `/admin`.
- **Processamento:**
  - Rodapé e texto dos termos com o canal.
  - Remoção dos cabeçalhos sem diferenciar maiúsculas e minúsculas no Sentry.
  - `/admin` sem URL nos logs da web.
- **Saída observável:** o rodapé mostra `contato@tasso.dev.br`; o evento do Sentry não tem os três
  cabeçalhos em nenhuma grafia.
- **Evidência / checkpoint:** teste de integração do `ScrubRequest` com cabeçalhos em grafias
  variadas; cenário manual do rodapé em 375 px e 1024 px.
- **Bloqueado por:** Nenhum.

---

## Contratos e Fronteiras

O mapeamento de respostas está em [`contracts.md`](contracts.md). Não há operação nova nem schema
novo.

### Percurso de dados sensíveis

| Dado | Mudança nesta entrega |
|---|---|
| Endereço de origem (IP) | Lido pelo limitador em memória, só como chave de contagem, e expirado com a janela. Nunca vai para logs, traces ou eventos |
| Identificador da conta admin no contador de 2FA | Em memória, expirado com a janela |
| Cabeçalhos `Authorization`, `Cookie` e `Referer` | Removidos de eventos do Sentry em qualquer grafia |

## Arquivos a Modificar e a Referenciar

### A modificar

| Caminho | Fatia | Alteração |
|---|---|---|
| `src/InflueConnect.Api/Extensions/PipelineExtensions.cs:13-16` | H-1 | Cabeçalhos encaminhados no início; rate limiter antes do `AccountGate` |
| `src/InflueConnect.Api/Extensions/RateLimitingExtensions.cs:19-22` | H-1 | Partição pela origem resolvida |
| `web/src/app/accounts-api.ts` | H-1 | Repasse de `X-Forwarded-For` |
| `deploy/proxy/Caddyfile` | H-1 | `trusted_proxies` com as faixas do Cloudflare, `client_ip_headers` e `X-Forwarded-For` com a origem resolvida |
| `deploy/docker-compose.deploy.yml`, `deploy/.env.deploy.example`, `docker-compose.yml`, `.env.example` | H-1 | `Network__TrustedProxies` |
| `src/Modules/Accounts/.../ResetPassword/ResetPassword.cs` | H-2 | Rotação de `SessionVersion` |
| `src/Modules/Accounts/.../SuspendAccount/SuspendAccount.cs` | H-2 | Invalida os `MfaChallenge` abertos |
| `src/Modules/Accounts/.../Common/LoginIssuer.cs`, `.../VerifyMfa/VerifyMfa.cs` | H-2 | Contador de 2FA por conta |
| `src/Modules/Accounts/.../GoogleLogin/GoogleLogin.cs` | H-2 | Suspensão checada antes de ligar o Google ou confirmar o e-mail |
| `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsEmailExtensions.cs:35` | H-3 | Handler de resiliência no cliente do Resend |
| `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsModuleExtensions.cs:62`, `:102` | H-3 | Limite do cache; 404 com corpo em vez da `MapFallback` vazia |
| `web/src/app/session-cookie.ts`, `web/src/proxy.ts`, `web/src/app/account-area.tsx`, `web/src/app/pending-mfa.ts`, actions de `anunciante/perfil` e `admin/contas/[id]` | H-3 | Validação do cookie, limpeza em `401`, remoção do desafio anterior |
| `src/InflueConnect.Infra.Observability/Extensions/ObservabilityExtensions.cs:170-174` | H-4 | Remoção dos cabeçalhos sem diferenciar maiúsculas e minúsculas |
| `web/src/app/layout.tsx`, `web/src/app/termos/[versao]/page.tsx`, `web/next.config.ts:6-10` | H-4 | Rodapé, texto dos termos, `/admin` sem URL nos logs |

### A referenciar (não alterar)

| Caminho | Por que consultar |
|---|---|
| `src/InflueConnect.Api/Authorization/AccountGate.cs` | Comparação de `SessionVersion` que a redefinição passa a acionar |
| `src/Modules/Accounts/InflueConnect.Accounts.Api/Authorization/LoginAttempts.cs` | Padrão do contador em memória a seguir no 2FA |
| `src/Modules/Accounts/.../AccountsGoogleExtensions.cs:27-34` | Exemplo do handler de resiliência já usado |
| `/usr/local/sbin/influeconnect-firewall-cloudflare.sh` (VPS) e `docs/foundation/plataforma.md` | Fonte das faixas do Cloudflare |

## Riscos e Preocupações

| Preocupação | Local | Impacto | Mitigação |
|---|---|---|---|
| Partição do limite pelo endereço da conexão | `RateLimitingExtensions.cs:21` | Todas as pessoas atrás do proxy dividem um contador | H-1 |
| Gate de conta antes do limitador | `PipelineExtensions.cs:15-16` | Excesso de requisições consulta o banco | H-1 |
| Fallback do admin sem corpo | `AccountsModuleExtensions.cs:102` | 404 fora do contrato | H-3 |
| Remoção de cabeçalhos com diferença de maiúsculas | `ObservabilityExtensions.cs:172-174` | `authorization` em minúsculas vazaria no Sentry | H-4 |
| **Incerto:** nomes das opções de proxies confiáveis do ASP.NET Core no .NET 10 (`KnownNetworks`/`KnownIPNetworks`) e as diretivas `trusted_proxies`/`client_ip_headers` do Caddy | — | Configuração errada aceitaria origem forjada | Conferir na documentação durante a implementação; o teste do cabeçalho forjado (H-1) é a garantia |

## Decisões Técnicas

- **TD-H1 — Um salto confiável por vez.** O Caddy confia no Cloudflare e a API confia na rede
  interna. Cada um lê só o salto anterior.
  - Rejeitada: a API confiar diretamente no Cloudflare, porque ela não recebe conexão do Cloudflare.
- **TD-H2 — `Network__TrustedProxies` vazio por padrão.** Esquecer a configuração resulta em "não
  confiar em ninguém", que é o comportamento seguro. Em deploy, o compose informa as redes internas.
- **TD-H3 — Contador de 2FA em memória, por conta.** Mesma premissa e mesmo padrão do `LoginAttempts`.
  - Rejeitada: tabela no banco, que é mais durável, mas é escrita a cada falha e não traz ganho com
    instância única.
- **TD-H4 — Termos provisórios citam o canal sem nova versão vigente.** Exigir novo aceite de todos
  por uma mudança em texto provisório geraria atrito sem efeito jurídico antes da OD8.

Nenhuma ADR nova. As decisões aplicam o baseline (limite de taxa, LGPD) e a ADR-004 (proxy).

## Verificação

- **Cenários críticos:**
  - duas origens com proxy confiável;
  - cabeçalho forjado sem proxy confiável;
  - 11ª falha de 2FA espalhada em vários desafios;
  - token anterior à redefinição;
  - desafio aberto de conta suspensa;
  - `googleLogin` de conta suspensa sem efeito colateral;
  - Resend acima do timeout.
- **Ambiente:** Testcontainers (já existe); `TimeProvider` falso; `HttpMessageHandler` controlado
  para o Resend; servidor de teste da API com a lista de proxies confiáveis configurada.
- **Verificação dos contratos:** os testes de ponta a ponta conferem status e `code` contra o
  `api-contract.yaml` 1.0.1.

## Architecture Decision Records

- [ADR-003](../../docs/adr/adr-003.md): conforme (sessão, 2FA do admin).
- [ADR-004](../../docs/adr/adr-004.md): conforme (proxy Caddy atrás do Cloudflare).
