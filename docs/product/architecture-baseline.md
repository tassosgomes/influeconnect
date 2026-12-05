---
tsg_artifact: architecture-baseline
product: influeconnect
version: 1.0
status: approved
updated: 2026-12-05
sources: docs/product/vision.md@1.0, docs/product/domain-map.md@1.0
---

# Baseline Arquitetural — InflueConnect

> Regras estruturais que toda funcionalidade segue. Não projeta funcionalidades nem define em que
> fase cada parte aparece: isso é do backlog. Decisões com rastreio próprio estão nas ADRs
> [001](../adr/adr-001.md), [002](../adr/adr-002.md) e [003](../adr/adr-003.md).

## Restrições herdadas

| Origem | Restrição |
|---|---|
| Visão §4 | Custo de infraestrutura baixo; mercado só Brasil (BRL, pt-BR); LGPD e guia CONAR |
| Visão §4 | Stripe para cobrar passe, créditos, destaque e Pro. Contas brasileiras não têm Pix recorrente |
| Visão, D1 | Etapa 1 sem intermediar pagamento entre as partes; Custódia e Repasse só na Contratação Protegida |
| Domain Map | 9 domínios, com donos de dados definidos na tabela de dependências; Administração é uma visão sobre os domínios (DM6) |
| Sócios (2026-12-05) | Backend em .NET (domínio do time); web em Next.js; mobile cedo, em .NET MAUI; login por e-mail e senha e Google; tudo em containers, começando em VPS Hostinger; Resend, Sentry, Cloudflare R2 e GitHub Actions |

## Estilo Arquitetural

**Monólito modular em .NET**, com uma API HTTP única consumida pela web e pelo mobile
([ADR-001](../adr/adr-001.md)).

| Unidade | Tecnologia | Papel |
|---|---|---|
| **API** | ASP.NET Core (.NET LTS vigente) | Toda a regra de negócio. Um módulo por domínio do Domain Map |
| **Worker** | Mesmo código da API, outro processo | Jobs em segundo plano e despacho de eventos (outbox). Mesmo build, outro ponto de entrada |
| **Web** | Next.js | Apresentação: landing, vitrines públicas com renderização no servidor (SEO), áreas logadas de anunciante e criador, área de administração. **Nenhuma regra de negócio** |
| **Mobile** | .NET MAUI | Consome a mesma API. Fica fora do primeiro recorte; o MVP usa a web responsiva instalável (PWA) |

**Agrupamento dos domínios.** Grupo inicial: todos os módulos no mesmo processo da API e no mesmo
banco, em schemas separados.

| Módulo | Domínio | Observação |
|---|---|---|
| `Accounts` | Contas e Acesso | Autoridade de identidade ([ADR-003](../adr/adr-003.md)) |
| `Creators` | Vitrine de Criadores | Dono provisório das listas de região, nicho e rede |
| `Verification` | Verificação | Inclui KYC quando existir |
| `Discovery` | Descoberta | Mantém projeção própria para busca, derivada de eventos |
| `Connections` | Conexões | Contato, conversa, mural |
| `Engagements` | Contratações | Contratação confirmada e, depois, protegida |
| `Billing` | Monetização | Único módulo que fala com o Stripe para receita própria |
| `Reputation` | Reputação | — |
| `Escrow` | Custódia e Repasse | **Candidato prioritário à extração** (ver critério abaixo) |

O código usa nomes em inglês. O mapeamento para a linguagem ubíqua em português fica no glossário
da visão e nos domain docs.

**Critério de extração de um módulo para serviço próprio.** Um módulo só sai do monólito quando ao
menos um gatilho ocorrer, e a extração exige ADR:

1. exigência regulatória, contratual ou de provedor de pagamento de isolar dados ou processo
   (gatilho esperado para `Escrow`);
2. necessidade de escala ou disponibilidade claramente diferente do resto, medida em produção;
3. ciclo de deploy que trava outros módulos de forma recorrente.

Como os módulos já se comunicam só por contratos públicos e eventos, extrair um módulo é trocar a
chamada em processo por HTTP e o barramento em processo por um broker. Isso não muda a regra de
negócio.

## Princípios de Interação entre Domínios

- **Contrato público por módulo.** Cada módulo expõe uma fachada (interfaces e DTOs próprios) num
  projeto de contratos. Nenhum módulo referencia entidades, repositórios ou o `DbContext` de outro.
- **Síncrono quando a resposta decide a operação.** Exemplo: Conexões pergunta à Monetização se o
  contato pode ser aberto. A chamada é em processo, pela fachada.
- **Assíncrono quando é consequência.** Exemplos: Verificação aprova um perfil e a Descoberta
  atualiza a projeção; Contratações confirma uma contratação e a Reputação libera a avaliação. O
  canal são eventos de integração publicados via **outbox transacional** no Postgres e entregues
  pelo Worker. Não há broker externo no grupo inicial.
- **Direção das dependências segue o Domain Map.** Dependência que não está na tabela de
  dependências do mapa é lacuna do mapa: volta para lá antes de ser criada no código.
- **Administração** é uma área da web que chama operações administrativas expostas por cada módulo.
  Não existe módulo "Admin" com regra própria.

## Regras de Propriedade dos Dados

- **Um banco Postgres, um schema por módulo** (`accounts`, `creators`, `verification`, ...).
  Cada módulo lê e escreve só no próprio schema, com migrações próprias.
- **Sem chave estrangeira, join ou view entre schemas.** Referência a dado de outro módulo é um
  identificador opaco.
- **Projeções derivadas são permitidas** e pertencem a quem as mantém. Exemplo: a projeção de busca
  da Descoberta. Elas são atualizadas por eventos, podem ser reconstruídas a partir dos donos e
  nunca são escritas por outro módulo.
- **Dados declarados e dados verificados** do criador ficam em módulos diferentes (Domain Map DM1).
  Só `Verification` escreve métricas verificadas.
- **Arquivos** (evidências de verificação, mídia kit, fotos) ficam em **armazenamento de objetos
  compatível com S3**, com bucket ou prefixo por módulo. Evidências são **privadas** e acessadas só
  por URL assinada de curta duração. O banco guarda apenas a referência.
- **Dinheiro** é guardado e trafegado como **inteiro em centavos de BRL**.
- **Dados pessoais:** cada módulo declara, no domain doc ou na TechSpec, quais dados pessoais
  guarda, para quê e por quanto tempo. Esse inventário alimenta o registro simplificado de
  operações da LGPD. A política de retenção global é ponto aberto.

## Padrões de Comunicação

**API externa (web e mobile)**

- REST/JSON sob `/api/v1`, com o versionamento declarado em `servers`, conforme as convenções HTTP
  da `tsg-flow-contract-creator`. Paths e recursos em inglês, no plural; campos em `camelCase`.
- **Contrato primeiro:** OpenAPI por módulo, validado pelo ruleset. A web e, depois, o mobile usam
  clientes gerados a partir do contrato.
- **Sem envelope em recurso único.** Coleções paginadas usam `{ "data": [], "pagination": {...} }`
  com `_page` e `_size`.
- Erros em `application/problem+json` (RFC 9457), com `code` estável e `traceId`. O prefixo do
  `code` identifica o módulo (ex.: `CONNECTIONS_NO_CONTACT_RIGHT`).
- Dinheiro como inteiro em centavos, com a moeda implícita BRL documentada no contrato. Datas em
  ISO 8601 UTC.
- **Sem endpoints por cliente.** Web e mobile usam a mesma API; um BFF específico exige ADR.

**Tempo real**

- **SignalR** na API para o chat (Conexões) e para avisos em tela. O hub só entrega mensagens: a
  regra (quem pode falar com quem, o que pode ser enviado) fica no módulo.

**Integrações externas — sempre atrás de camada anticorrupção no módulo dono**

| Integração | Módulo dono | Regra |
|---|---|---|
| Stripe (passe, créditos, destaque, Pro) | `Billing` | Pagamento só em telas hospedadas pelo Stripe (Checkout/Billing): o sistema nunca vê dados de cartão. **Webhooks assinados** são a fonte de verdade do status de pagamento e são processados de forma idempotente. Passe recorrente no cartão; Pix só em pagamento avulso |
| Google (login) | `Accounts` | OAuth via ASP.NET Core Identity ([ADR-003](../adr/adr-003.md)) |
| APIs de Instagram e TikTok | `Verification` | Só quando a verificação automática existir |
| E-mail transacional (confirmação de conta, senha, avisos) | Porta de envio comum, chamada pelos módulos | **Resend**, atrás da porta de envio, trocável por configuração. O conteúdo enviado tem só o necessário |
| Sentry (erros e traces) | Transversal | Coleta com remoção de dados pessoais ligada; nenhum dado pessoal em contexto, breadcrumbs ou tags |
| Provedor da Contratação Protegida | `Escrow` | Escolha futura, com ADR própria. Nenhum outro módulo conhece o provedor |

## Princípios de Segurança

- **Identidade:** a API é a única autoridade ([ADR-003](../adr/adr-003.md)). Login por e-mail e
  senha (com confirmação de e-mail) e por Google. **2FA obrigatório para administradores.**
- **Sessão:** a web guarda a sessão em cookie `HttpOnly`, `Secure` e `SameSite`, e chama a API pelo
  servidor do Next.js. O mobile usa token de acesso curto com refresh, guardado no armazenamento
  seguro do aparelho.
- **Autorização** em duas camadas: papel (`Advertiser`, `Creator`, `Admin`) e posse do recurso (o
  criador só altera a própria vitrine; só as partes leem a conversa). A checagem fica no módulo,
  nunca só na interface.
- **Proteção contra abuso:** limite de taxa no login, cadastro, recuperação de senha, abertura de
  contato e envio de mensagens.
- **LGPD:**
  - coletar o mínimo necessário;
  - registrar a versão aceita dos termos (Contas);
  - manter canal com o titular;
  - não registrar dados pessoais em logs, traces ou mensagens de erro;
  - TLS em todo tráfego externo;
  - backups cifrados.
- **Segredos** só por variáveis de ambiente ou cofre do ambiente, nunca no repositório.
- **Pagamentos:** cartão nunca trafega pelo sistema (escopo PCI mínimo); webhooks com verificação de
  assinatura e proteção contra reprocessamento.
- **Arquivos enviados:** validação de tipo e tamanho, URLs assinadas e bucket de evidências privado.

## Padrões de Observabilidade

- **OpenTelemetry** como padrão de instrumentação na API, no Worker e no servidor do Next.js.
- **Sentry** é o destino de erros e traces (API, Worker e Web, no servidor e no navegador). Ele é
  um operador de dados no exterior: o envio de dados pessoais fica desligado e a coleta passa por
  remoção de PII.
- **Logs estruturados (JSON)** com `traceId`, módulo e operação. Sem dado pessoal.
- O `traceId` do erro `problem+json` é o mesmo do trace, para ligar a reclamação do usuário ao
  registro técnico.
- **Health checks** de vida e prontidão em cada container.
- **Métricas de negócio mínimas** por evento: cadastros, perfis verificados, contatos abertos,
  passes e créditos vendidos e **contratações confirmadas** (critério de sucesso da visão).

## Tratamento de Erros

- Dentro dos módulos, falha de regra de negócio é **resultado explícito**, não exceção. O
  tratamento global converte esse resultado em `422` com `code` estável, e falhas inesperadas em
  `500` sem detalhe interno.
- Validação de entrada responde `400` com `errors` por campo.
- Chamadas externas (Stripe, e-mail, armazenamento) têm timeout e retry com backoff.
  Webhooks e consumidores de eventos são **idempotentes**.
- Evento que falha repetidamente vai para uma fila de falhas no próprio outbox, com alerta. Ele não
  é descartado.

## Versionamento

- **API:** major na URL (`/api/v1`). Breaking change exige nova major; mudanças aditivas não.
- **Eventos de integração:** nome com versão (ex.: `ProfileVerified.v1`). Consumidores toleram
  campos novos.
- **Banco:** migrações versionadas por módulo, aplicadas no deploy, sempre compatíveis com a versão
  anterior do código durante a troca.
- **Contratos internos de módulo** não têm versão: mudam junto, no mesmo repositório.

## Premissas de Escalabilidade

- **Volume inicial baixo** (piloto no Rio de Janeiro). Uma instância da API, uma do Worker, uma da
  web e um Postgres atendem.
- **API sem estado:** sessão em cookie ou token, arquivos no armazenamento de objetos. Para escalar
  horizontalmente, a única peça adicional é um backplane para o SignalR.
- **Busca** começa no próprio Postgres (projeção da Descoberta com índices e busca textual). Mecanismo
  de busca dedicado só com evidência de limite, e com ADR.
- **Sem cache distribuído** no início. Cache entra por necessidade medida.
- **Ambientes e hospedagem** ([ADR-002](../adr/adr-002.md)):
  - desenvolvimento local em Docker Compose;
  - homologação e produção do piloto em VPS com containers, preferencialmente em São Paulo;
  - **backup automático do Postgres e dos arquivos no Cloudflare R2** (fora da VPS), cifrado e com
    restauração testada, como condição para produção;
  - migrar para serviço gerenciado quando surgir um gatilho objetivo (uso, disponibilidade exigida
    ou início da Custódia e Repasse). A migração é só de configuração.

## Guardrails Arquiteturais

1. **Regra de negócio só na API.** Web e mobile não decidem nada que a API não confirme.
2. **Um módulo, um domínio, um schema.** Sem acesso cruzado a tabelas, sem FK e sem join entre
   schemas.
3. **Comunicação entre módulos só por fachada pública ou evento de integração.** Referenciar
   internals de outro módulo quebra o build. A regra é verificada por teste de arquitetura.
4. **Dependência nova entre domínios precisa existir no Domain Map** antes de existir no código.
5. **Integração externa só atrás de camada anticorrupção no módulo dono:** Stripe só em `Billing`
   (e futuramente o provedor de custódia só em `Escrow`), Google só em `Accounts`, redes sociais
   só em `Verification`.
6. **`Billing` e `Escrow` não se misturam.** Receita própria e dinheiro de terceiros não
   compartilham tabelas, provedor nem fluxo (Domain Map DM3).
7. **Contrato antes do código** para toda operação externa. O OpenAPI commitado passa no ruleset.
8. **Tudo roda em container, configurado por ambiente,** sem dependência de recurso proprietário de
   provedor de hospedagem.
9. **Nenhum dado pessoal em log, trace ou erro.**
10. **Mudança nestas regras exige ADR** e revisão deste baseline.

## Pontos abertos do baseline

| ID | Ponto | Situação |
|---|---|---|
| AB1 | Provedor de e-mail transacional | **Decidido:** Resend |
| AB2 | Observabilidade e destino dos backups | **Decidido:** Sentry; backups no Cloudflare R2 |
| AB3 | Provedor de VPS e esteira de deploy | **Decidido:** VPS Hostinger (localização Brasil, se disponível na contratação); build, imagens e deploy por GitHub Actions |
| AB4 | Política de retenção de dados pessoais | Aberto. **Bloqueia o lançamento em produção**, não o desenvolvimento. Decide-se com OD8 (validação jurídica) |
| AB5 | Tecnologia do mobile | **Decidido:** .NET MAUI |
| AB6 | Provedor da Contratação Protegida | Aberto. **Bloqueia só as capacidades da Contratação Protegida** (C17–C23), com ADR própria antes delas |
| AB7 | Armazenamento de arquivos da aplicação (evidências, mídia kit) | **Decidido:** Cloudflare R2 (compatível com S3), com buckets separados para arquivos e backups |

Resend e Sentry são operadores com dados fora do Brasil. A transferência internacional entra na
validação jurídica (OD8).
