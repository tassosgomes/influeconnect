---
tsg_artifact: prd
product: influeconnect
capability: CAP-001
version: 1.0
status: approved
updated: 2026-12-06
sources: docs/product/capabilities.md@1.0, docs/product/architecture-baseline.md@1.0, work/cap-001-cadastro-acesso/prd.md@1.0
---

# PRD — CAP-001 Cadastro e acesso: endurecimento

## Visão Geral

A CAP-001 foi entregue (PRs #8 e #10), e a revisão completa a aprovou sem bloqueios. A mesma revisão
registrou 15 recomendações em `work/cap-001-cadastro-acesso/prd_review.md`. Algumas delas não quebram
nenhuma jornada hoje, mas viram falha de segurança ou de disponibilidade assim que pessoas reais
usarem o sistema. Esta entrega fecha essas brechas antes de a homologação receber acesso externo e
antes do piloto.

O valor é proteger contas e o canal de acesso:
- o limite de tentativas precisa diferenciar quem abusa de quem usa normalmente;
- trocar a senha ou suspender uma conta precisa encerrar o acesso de fato;
- o segundo fator do administrador não pode ser contornado abrindo desafios novos;
- a plataforma precisa publicar o canal de contato do titular, exigido pela LGPD para ir a
  produção.

## Rastreabilidade

### Capacidade e fronteiras

- **Capacidade:** CAP-001 — Cadastro e acesso.
- **Escopo desta entrega:** segundo PRD da CAP-001, de endurecimento, sem capacidade nova. Ele cobre
  as recomendações 1, 2, 3, 6, 7, 8, 9, 12 e 13 da revisão completa, e parte da 11 (canal LGPD,
  privacidade de logs e Sentry).
- **Fora desta entrega:**
  - exclusão e exportação de conta pelo titular, que continuam num PRD próprio antes do lançamento
    (OD8/AB4);
  - recomendações de organização de código e testes extras sem efeito de comportamento (4, 5, 10 e
    14), que ficam como dívida registrada em `prd_review.md`;
  - documentação da plataforma (15), que segue fora do fluxo.
- **Domínios atravessados:** Contas e Acesso (sem domain doc; as regras continuam neste PRD e no PRD
  original).
- **Dependências entre capacidades:** nenhuma nova. CAP-002, CAP-005 e CAP-006 herdam o acesso
  endurecido.
- **Restrições do baseline:**
  - proteção contra abuso por limite de taxa;
  - nenhum dado pessoal em logs, traces ou erros;
  - a API como autoridade de identidade (ADR-003);
  - deploy atrás do Cloudflare e do proxy reverso (ADR-004).

### Vision Doc

- **Restrições globais aplicáveis:** LGPD (canal com o titular, minimização em logs), segurança de
  acesso para o piloto.

### Domain Docs

- **Regras de negócio referenciadas:** RN-08, RN-10, RN-15 de `work/cap-001-cadastro-acesso/prd.md`.
- **Regras nascidas neste PRD:**
  - **RN-16** O limite de requisições e o bloqueio por tentativas consideram o **endereço de origem
    real** da pessoa, informado pela borda confiável (Cloudflare) e repassado pelos proxies da
    própria plataforma. Um cabeçalho de origem vindo de fora da cadeia confiável é ignorado.
  - **RN-17** Redefinir a senha encerra **todo** acesso aberto da conta, inclusive os tokens de
    acesso ainda dentro da validade.
  - **RN-18** Suspender uma conta invalida também os desafios de segundo fator que estiverem em
    aberto para ela.
  - **RN-19** As falhas de código do segundo fator são contadas **por conta de administrador**,
    somando todos os desafios, numa janela de tempo. Ao atingir o limite, a entrada administrativa
    fica temporariamente bloqueada.
  - **RN-20** Uma conta suspensa não sofre nenhuma alteração por um login com Google: o Google não é
    ligado e o e-mail não é confirmado.
  - **RN-21** O limite de requisições é aplicado **antes** de qualquer consulta à conta, inclusive
    em rotas autenticadas.
  - **RN-22** A plataforma publica um canal de contato do titular de dados nos termos de uso e no
    rodapé das páginas.

## Objetivos

- Nenhuma jornada de acesso depende de um contador compartilhado entre pessoas diferentes.
- Trocar a senha ou suspender uma conta corta o acesso de imediato, sem janela residual.
- O segundo fator do administrador resiste a tentativas repetidas espalhadas em vários desafios.
- Falhas e lentidão do provedor de e-mail não travam o Worker.
- Requisito LGPD de canal do titular atendido antes de produção.

## Histórias de Usuário

- Como **pessoa usuária**, quero não ser bloqueada por causa do tráfego de outras pessoas, para
  conseguir entrar quando eu acertar a minha senha.
- Como **pessoa usuária** que trocou a senha por suspeita de invasão, quero que qualquer acesso
  aberto com a senha antiga deixe de funcionar na hora.
- Como **administrador**, quero que alguém com a minha senha não consiga adivinhar o código do
  segundo fator abrindo desafios novos.
- Como **titular de dados**, quero saber como falar com a plataforma sobre os meus dados.

## Funcionalidades Principais

### RF-10: Limite por origem real

**Descrição:** o limite de requisições das rotas públicas e o bloqueio por tentativas usam o endereço
de origem real da pessoa. A cadeia confiável é Cloudflare, depois o proxy reverso, depois o servidor
da web, e só ela pode informar a origem. Fora dela, vale o endereço da conexão.

**Critérios de Aceitação:**

- **Given** duas pessoas com origens diferentes passando pela mesma cadeia de proxies
  **When** uma delas excede o limite de requisições
  **Then** só ela recebe `429`, e a outra continua sendo atendida normalmente.

- **Given** uma requisição que chega direto, sem passar pela cadeia confiável, com um cabeçalho de
  origem forjado
  **When** ela é avaliada pelo limite
  **Then** o cabeçalho é ignorado e vale o endereço da conexão.

- **Given** o servidor da web chamando a API em nome de uma pessoa
  **When** a API aplica o limite
  **Then** a origem considerada é a da pessoa, repassada pela web, e não a do servidor da web.

**Prioridade:** Must Have
**Rastreabilidade:** RN-16, RN-21

### RF-11: Limite antes da consulta à conta

**Descrição:** o limite de requisições roda antes da checagem de conta (situação e termos), para que
o excesso de requisições não gere consultas ao banco.

**Critérios de Aceitação:**

- **Given** uma origem acima do limite em uma rota autenticada
  **When** ela faz nova requisição
  **Then** recebe `429` sem que a conta seja consultada.

**Prioridade:** Must Have
**Rastreabilidade:** RN-21

### RF-12: Redefinição de senha encerra todo acesso

**Descrição:** além de revogar os tokens de renovação, como já acontece hoje, redefinir a senha
invalida os tokens de acesso emitidos antes da redefinição.

**Critérios de Aceitação:**

- **Given** uma pessoa com um token de acesso ainda válido
  **When** a senha da conta é redefinida
  **Then** a próxima requisição com esse token recebe `401 ACCOUNTS_UNAUTHENTICATED`, e um login
  com a nova senha funciona normalmente.

**Prioridade:** Must Have
**Rastreabilidade:** RN-17

### RF-13: Suspensão invalida desafios de segundo fator

**Descrição:** suspender uma conta de administrador invalida os desafios de segundo fator abertos para
ela.

**Critérios de Aceitação:**

- **Given** um administrador com um desafio de segundo fator em aberto
  **When** a conta é suspensa
  **Then** verificar o código daquele desafio responde `422 ACCOUNTS_TOKEN_INVALID_OR_EXPIRED` e
  nenhuma sessão é emitida.

**Prioridade:** Must Have
**Rastreabilidade:** RN-18

### RF-14: Falhas de segundo fator por conta

**Descrição:** as falhas de código são somadas por conta de administrador, em todos os desafios.
Ao atingir o limite, novos logins administrativos daquela conta ficam temporariamente bloqueados.

**Critérios de Aceitação:**

- **Given** um administrador que errou o código em vários desafios seguidos
  **When** o total de falhas da conta atinge o limite na janela
  **Then** novas tentativas de login administrativo dessa conta respondem
  `429 ACCOUNTS_TOO_MANY_ATTEMPTS` com `Retry-After`, mesmo abrindo um desafio novo.

- **Given** um administrador que acerta o código antes do limite
  **When** a sessão é emitida
  **Then** o contador de falhas daquela conta é zerado.

**Prioridade:** Must Have
**Rastreabilidade:** RN-19

### RF-15: Login com Google não altera conta suspensa

**Descrição:** a checagem de conta suspensa acontece antes de ligar o Google ou confirmar o e-mail.

**Critérios de Aceitação:**

- **Given** uma conta suspensa sem Google ligado e com e-mail não confirmado
  **When** alguém tenta entrar com Google usando o e-mail dela
  **Then** a resposta é `403 ACCOUNTS_ACCOUNT_SUSPENDED`, o Google não é ligado e o e-mail
  continua não confirmado.

**Prioridade:** Must Have
**Rastreabilidade:** RN-20, RN-10

### RF-16: Envio de e-mail resiliente

**Descrição:** o envio pelo provedor de e-mail tem tempo máximo de espera e novas tentativas
controladas. Uma falha persistente vai para a nova tentativa do outbox, sem travar o processamento
dos outros eventos.

**Critérios de Aceitação:**

- **Given** o provedor de e-mail lento além do tempo máximo
  **When** o Worker envia uma mensagem
  **Then** o envio é interrompido, a mensagem volta para nova tentativa do outbox e os outros
  eventos continuam sendo processados.

**Prioridade:** Must Have
**Rastreabilidade:** RN-15 (aviso sem revelar conta continua valendo)

### RF-17: Sessão da web robusta

**Descrição:** a web rejeita cookies de sessão malformados sem erro interno e, quando a API recusa a
sessão (`401`), apaga o cookie antes de levar a pessoa a `/entrar`. A memória usada para desafios e
sessões pendentes tem limite.

**Critérios de Aceitação:**

- **Given** um cookie de sessão adulterado ou curto demais
  **When** a pessoa acessa uma página logada
  **Then** o cookie é descartado e ela vai para `/entrar`, sem erro 500.

- **Given** uma sessão recusada pela API com `401`
  **When** a página logada é carregada ou uma ação é enviada
  **Then** o cookie é apagado e o cabeçalho deixa de mostrar "Sair".

**Prioridade:** Should Have
**Rastreabilidade:** RN-17

### RF-18: 404 consistente na administração

**Descrição:** `GET /admin/accounts/{accountId}` com identificador que não é UUID responde
`404 ACCOUNTS_NOT_FOUND` em `application/problem+json`, igual a um UUID inexistente.

**Critérios de Aceitação:**

- **Given** um administrador autenticado
  **When** consulta `/admin/accounts/nao-e-uuid`
  **Then** recebe `404` com `code` `ACCOUNTS_NOT_FOUND` e `traceId`.

**Prioridade:** Should Have
**Rastreabilidade:** RN-11

### RF-19: Canal do titular e privacidade dos registros

**Descrição:** os termos de uso e o rodapé de todas as páginas publicam o canal de contato do titular
de dados. Os registros e o Sentry não guardam `Authorization`, `Cookie` nem `Referer`, sem diferença
entre maiúsculas e minúsculas no nome do cabeçalho. A área `/admin` não registra URLs de requisição
nos logs da web.

**Critérios de Aceitação:**

- **Given** qualquer página da web
  **When** a pessoa olha o rodapé
  **Then** vê o canal de contato do titular, também presente no texto dos termos.

- **Given** uma requisição com esses cabeçalhos em qualquer grafia
  **When** um erro é enviado ao Sentry
  **Then** nenhum deles aparece no evento.

**Prioridade:** Must Have
**Rastreabilidade:** RN-22

## Experiência do Usuário

- Mensagens de `429` continuam orientando a tentar mais tarde ou a recuperar a senha.
- O rodapé traz "Privacidade e dados pessoais: `<canal>`", com link para os termos.
- Nenhuma tela nova.

## Decisões de Produto

| ID | Decisão | Alternativas descartadas e motivo | Impacto | Registro |
|---|---|---|---|---|
| DP-07 | Endurecimento num segundo PRD da CAP-001, antes da CAP-002 (decisão do usuário em 2026-12-06) | Seguir para a CAP-002 e endurecer antes do piloto: o risco de limite compartilhado já afeta a homologação com mais de uma pessoa | Ordem do backlog | — |
| DP-08 | Canal do titular: `contato@tasso.dev.br` enquanto o domínio temporário `tasso.dev.br` estiver em uso; troca junto com o domínio definitivo (aprovado em 2026-12-06) | Formulário próprio: mais escopo, sem ganho no piloto | RF-19 | — |

## Restrições Técnicas de Alto Nível

- A cadeia confiável é Cloudflare, depois o proxy reverso (ADR-004), depois o servidor da web, nessa
  ordem. A configuração precisa funcionar em desenvolvimento local, sem Cloudflare.
- Nenhum dado pessoal em logs, traces ou erros (baseline).

## Não-Objetivos (Fora de Escopo)

- Exclusão e exportação de conta pelo titular.
- Cache distribuído, ou contadores compartilhados entre várias instâncias da API. A premissa
  continua sendo de instância única (baseline).
- Organização de código sem efeito de comportamento (recomendações 4, 5, 10 e 14).
- Mudanças no texto jurídico dos termos além do canal do titular (OD8).

## Métricas de Sucesso

| Métrica | Definição | Alvo | Prazo |
|---|---|---|---|
| Bloqueios por limite atribuídos à origem certa | `429` emitidos para a origem que excedeu ÷ total de `429` | 100% nos testes | Na entrega |
| Acesso residual após troca de senha ou suspensão | Requisições aceitas com token anterior ao evento | 0 | Na entrega |

## Riscos e Mitigações

- **Configurar errado a cadeia confiável** e passar a aceitar origem forjada. Mitigação: o critério
  de aceite do RF-10 cobre o cabeçalho forjado fora da cadeia; as faixas do Cloudflare são as mesmas
  já usadas pelo firewall.
- **Bloquear administradores legítimos** com o novo contador de 2FA. Mitigação: janela curta, zerada
  no sucesso, com `Retry-After`.

## Questões em Aberto

Nenhuma. Resolvidas na aprovação de 2026-12-06:

- **DP-08:** canal do titular `contato@tasso.dev.br`. O domínio temporário é `tasso.dev.br`.
- **RF-14:** 10 falhas de segundo fator por conta em 15 minutos levam a um bloqueio de 15 minutos.
  O contador é zerado quando o código é acertado.
