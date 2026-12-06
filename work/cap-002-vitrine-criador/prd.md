---
tsg_artifact: prd
product: influeconnect
capability: CAP-002
version: 1.0
status: approved
updated: 2026-12-06
sources: docs/product/capabilities.md@1.0, docs/product/vision.md@1.0, docs/product/domain-map.md@1.0, docs/product/architecture-baseline.md@1.0, work/cap-001-cadastro-acesso/prd.md@1.0
---

# PRD — CAP-002 Vitrine do criador

## Visão Geral

A vitrine é o que o anunciante procura e paga para contatar. Hoje o criador cria a conta (CAP-001) e
para numa página de boas-vindas. Esta entrega permite que ele monte e mantenha a própria vitrine:
perfil com foto, redes com @ e seguidores **declarados**, cidade-base, nichos, pacotes com preço de
referência e mídia kit. Quando ela está completa, o criador a publica e pode pausá-la quando quiser.

O valor de negócio:
- é a oferta do marketplace. Sem vitrines publicadas no Rio de Janeiro não há o que verificar
  (CAP-003), buscar (CAP-004) nem contatar (CAP-006);
- padroniza a informação (porte, nicho, cidade, preço), para o anunciante comparar criadores na
  mesma régua.

## Rastreabilidade

### Capacidade e fronteiras

- **Capacidade:** CAP-002 — Vitrine do criador.
- **Escopo desta entrega:** a capacidade **inteira**, com o mídia kit por links:
  - perfil público (nome, foto, bio), redes, cidade-base e nichos;
  - pacotes: criar, editar, pausar, reativar e excluir;
  - mídia kit com links de posts e informações de público;
  - publicar, pausar e republicar a vitrine;
  - prévia da vitrine, visível só para o próprio criador.
- **Fora desta entrega:**
  - galeria de imagens no mídia kit: posterior, sem fase definida;
  - página pública da vitrine e busca: CAP-004 (MVP);
  - verificação, selo e seguidores verificados: CAP-003 (MVP);
  - destaque e plano Pro: CAP-010 e CAP-011 (Fase 2).
- **Domínios atravessados:** Vitrine de Criadores, sem domain doc porque é a única capacidade do
  domínio (as regras nascem aqui), e Contas e Acesso, como provedor da conta.
- **Junta entre os domínios** (Domain Map):
  - **Contas e Acesso** é dono da conta, do papel, da situação e da confirmação de e-mail. A Vitrine
    só consulta;
  - **Vitrine** é dona de tudo o que o criador declara. **Verificação** lê o que foi declarado e é a
    única que atesta. Declarado e verificado nunca se misturam (DM1);
  - **Vitrine** é dona provisória das listas de regiões e de nichos.
- **Dependências entre capacidades:** CAP-001. CAP-003, CAP-004, CAP-006 e CAP-011 consomem esta.
- **Restrições do baseline:** regra de negócio só na API; dinheiro em centavos de BRL; arquivos em
  armazenamento de objetos compatível com S3; nenhum dado pessoal em logs.

### Vision Doc

- **Capacidades atendidas:** C02 (redes, região e nicho do criador) e C04 (pacotes e mídia kit).
- **Restrições globais aplicáveis:** só Brasil (pt-BR, BRL); LGPD; guia CONAR; custo baixo.
- **Non-goals globais respeitados:** não atende criadores acima de 100 mil seguidores; não
  intermedia o pagamento (o preço é referência); não publica nas redes pelo criador.

### Domain Docs

- **Entidades envolvidas (Vitrine de Criadores):** Perfil do Criador, Rede vinculada, Região de
  atuação, Nicho, Pacote, Mídia kit.
- **Regras referenciadas (Contas e Acesso, CAP-001):** RN-01 (papel único), RN-07 (e-mail confirmado
  para publicar), RN-10 (conta suspensa).
- **Regras nascidas neste PRD** (a numeração começa em RN-30 para não colidir com a CAP-001):
  - **RN-30** Cada conta de criador tem no máximo uma vitrine. Só o dono a vê e edita nesta entrega.
  - **RN-31** A vitrine está em uma de três situações: **Rascunho** (nunca publicada), **Publicada**
    ou **Pausada** (já foi publicada e saiu do ar).
  - **RN-32** Para publicar, a vitrine precisa ter: nome público, foto, bio, ao menos uma rede,
    cidade-base, nicho principal e ao menos um pacote ativo. O mídia kit é opcional.
  - **RN-33** Só publica quem tem e-mail confirmado (aplica RN-07) e conta ativa.
  - **RN-34** O **porte** é definido pela rede com mais seguidores declarados: **nano** de 1.000 a
    9.999 e **micro** de 10.000 a 100.000 (D11). As redes não são somadas.
  - **RN-35** Com a maior rede abaixo de 1.000 ou acima de 100.000 seguidores, a vitrine não pode ser
    publicada. O criador pode montar e salvar o rascunho.
  - **RN-36** As redes aceitas são Instagram e TikTok, no máximo uma conta de cada.
  - **RN-37** O número de seguidores informado aqui é sempre **declarado**. A vitrine nunca o mostra
    como verificado.
  - **RN-38** A região de atuação é **uma cidade-base**: UF e município da lista padronizada, ambos
    obrigatórios.
  - **RN-39** O criador escolhe de 1 a 3 nichos numa lista fechada, e um deles é o **principal**.
  - **RN-40** Todo pacote tem preço de referência em reais, maior que zero. O valor final é combinado
    entre as partes, e a vitrine diz isso junto do preço.
  - **RN-41** Um pacote está **Ativo** ou **Pausado**. Só os ativos aparecem na vitrine.
  - **RN-42** Uma vitrine Publicada cumpre RN-32 o tempo todo. Alteração que quebraria o mínimo é
    recusada, com a explicação do que falta e a opção de pausar a vitrine antes.
  - **RN-43** Exceção a RN-42: atualizar os seguidores para fora da faixa de RN-35 é aceito, e a
    vitrine passa a Pausada. Corrigir o número com honestidade nunca pode ser impedido.
  - **RN-44** Alterações numa vitrine Publicada valem assim que são salvas.
  - **RN-45** Os textos livres (nome, bio, pacotes, títulos do mídia kit) não aceitam telefone,
    e-mail nem endereço de site. O contato acontece pela plataforma.
  - **RN-46** Os trabalhos do mídia kit são links de publicações do Instagram ou do TikTok, no máximo
    6. Outros endereços são recusados.
  - **RN-47** Quando a conta é suspensa, a vitrine deixa de estar disponível na hora. Na reativação,
    ela volta à situação em que estava.
  - **RN-48** O mesmo @ pode ser declarado em mais de uma vitrine. Quem é o dono de fato é atestado
    pela Verificação (CAP-003).
- **Eventos produzidos:** `vitrine.publicada`, `vitrine.pausada`, `vitrine.atualizada`,
  `vitrine.rede_alterada` (mudança de @ ou de seguidores, que interessa à Verificação).
- **Eventos consumidos:** `contas.conta_suspensa`, `contas.conta_reativada`.

## Termos Canônicos

| Termo | Definição de negócio | Escopo/Fonte |
|---|---|---|
| Nome público | Nome com que o criador aparece na vitrine. Pode ser diferente do nome da conta | Esta entrega |
| Seguidores declarados | Número informado pelo criador, sem conferência | Domain Map (DM1) |
| Porte | Nano ou micro, pela rede com mais seguidores | D11; critério nesta entrega (RN-34) |
| Cidade-base | Município de onde o criador atua | Esta entrega; é a *Região de atuação* do Domain Map |
| Nicho principal | O nicho que define o criador; aparece primeiro | Esta entrega |
| Prévia | A vitrine como o anunciante a verá, acessível só ao dono | Esta entrega |

## Objetivos

- Permitir que um criador do piloto saia das boas-vindas e publique a vitrine pelo celular, sem ajuda
  da operação.
- Garantir que toda vitrine publicada tenha porte, nicho, cidade e preço, para que os filtros da
  CAP-004 funcionem sobre todas.
- Medir onde os criadores param: rascunhos iniciados, etapas concluídas e vitrines publicadas.

## Histórias de Usuário

- Como **criador**, quero montar minha vitrine aos poucos, para terminar depois sem perder nada.
- Como **criador**, quero saber o que falta para publicar.
- Como **criador**, quero informar minhas redes e seguidores, para ser encontrado pelo meu porte.
- Como **criador**, quero oferecer pacotes com preço, para não responder orçamento do zero.
- Como **criador**, quero mostrar trabalhos e contar quem é meu público, para convencer o anunciante.
- Como **criador**, quero ver como minha vitrine vai aparecer antes de publicar.
- Como **criador**, quero pausar um pacote ou a vitrine quando estiver sem agenda.

## Funcionalidades Principais

### RF-01: Começar e retomar a vitrine

**Descrição:** o criador começa a vitrine a partir das boas-vindas e preenche em etapas: perfil,
redes, cidade e nichos, pacotes e mídia kit. Cada etapa é salva separadamente, e ele pode voltar a
qualquer uma. Uma lista mostra o que está pronto e o que falta para publicar.

**Critérios de Aceitação:**

- **Given** um criador sem vitrine
  **When** escolhe montar a vitrine
  **Then** a vitrine é criada como Rascunho e ele vai para a primeira etapa.

- **Given** um rascunho com perfil e redes salvos
  **When** o criador sai e volta, inclusive em outro aparelho
  **Then** encontra o que salvou e vê as etapas que faltam.

- **Given** um anunciante ou um administrador
  **When** tenta acessar a montagem da vitrine
  **Then** o acesso é negado.

- **Given** um criador
  **When** tenta abrir ou alterar a vitrine de outro
  **Then** o acesso é negado, sem revelar se ela existe.

**Prioridade:** Must Have
**Rastreabilidade:** RN-01, RN-30, RN-31

### RF-02: Perfil e foto

**Descrição:** o criador informa o nome público (2 a 60 caracteres), a bio (20 a 300 caracteres) e
uma foto em JPG, PNG ou WebP, de até 5 MB e com no mínimo 400 × 400 pixels. Ele ajusta o
enquadramento quadrado antes de salvar.

**Critérios de Aceitação:**

- **Given** um criador na etapa de perfil
  **When** informa nome, bio e foto válidos e salva
  **Then** os dados são salvos e aparecem na prévia.

- **Given** uma foto em outro formato, maior que 5 MB ou menor que 400 × 400
  **When** tenta enviar
  **Then** a foto é recusada, a mensagem diz qual limite falhou e a foto anterior continua.

- **Given** uma foto com localização gravada no arquivo
  **When** é enviada
  **Then** a versão guardada e exibida não contém a localização nem outros metadados.

- **Given** uma bio com telefone, e-mail ou endereço de site
  **When** tenta salvar
  **Then** o texto é recusado, com o trecho indicado e a explicação de que o contato é pela plataforma.

- **Given** uma foto já enviada
  **When** o criador a troca
  **Then** a nova passa a valer e a antiga é apagada.

**Prioridade:** Must Have
**Rastreabilidade:** RN-32, RN-45

### RF-03: Redes e porte

**Descrição:** o criador informa o @ e o número de seguidores do Instagram, do TikTok ou dos dois. A
plataforma mostra o porte resultante e avisa que os números ainda são declarados.

**Critérios de Aceitação:**

- **Given** 8.000 seguidores no Instagram e 30.000 no TikTok
  **When** o criador salva
  **Then** o porte é micro, porque vale a maior rede.

- **Given** a maior rede com 9.999 seguidores, ou com 10.000
  **When** o criador salva
  **Then** o porte é nano no primeiro caso e micro no segundo.

- **Given** a maior rede com 999 ou com 100.001 seguidores
  **When** o criador salva no rascunho
  **Then** os dados são salvos, e ele vê que a faixa aceita para publicar é de 1 mil a 100 mil.

- **Given** um @ digitado com ou sem "@", ou o endereço do perfil colado
  **When** o criador salva
  **Then** o mesmo @ é registrado nos três casos.

- **Given** um @ fora do formato aceito pela rede
  **When** tenta salvar
  **Then** o campo mostra o problema e nada é salvo naquela rede.

- **Given** uma vitrine Publicada
  **When** o criador atualiza a maior rede para 120.000 seguidores
  **Then** ele é avisado da consequência antes de confirmar; confirmando, o número é salvo e a vitrine
  passa a Pausada.

- **Given** uma vitrine Publicada com uma única rede
  **When** o criador tenta remover essa rede
  **Then** a remoção é recusada, com a opção de pausar a vitrine antes.

**Prioridade:** Must Have
**Rastreabilidade:** RN-34, RN-35, RN-36, RN-37, RN-42, RN-43, RN-48

### RF-04: Cidade-base e nichos

**Descrição:** o criador escolhe UF e município e de 1 a 3 nichos, marcando o principal. A lista de
nichos é um dado configurável pela operação. Versão inicial:

Gastronomia · Moda · Beleza e autocuidado · Fitness e esportes · Bem-estar · Maternidade e família ·
Casa e decoração · Viagem e turismo · Entretenimento e cultura pop · Música e dança · Humor ·
Tecnologia e games · Educação e carreira · Finanças e negócios · Pets · Automotivo ·
Arte e artesanato · Vida na cidade e dicas locais

**Critérios de Aceitação:**

- **Given** um criador na etapa de cidade e nichos
  **When** escolhe UF, município e um nicho e salva
  **Then** o nicho único é o principal e a etapa fica completa.

- **Given** três nichos escolhidos
  **When** o criador tenta marcar o quarto
  **Then** não consegue, e vê que o limite é três.

- **Given** dois ou mais nichos sem principal definido
  **When** tenta salvar
  **Then** é pedido que escolha o principal.

- **Given** uma UF escolhida
  **When** o criador troca a UF
  **Then** o município é limpo e precisa ser escolhido de novo.

- **Given** um nicho desativado pela operação
  **When** um criador que já o usa abre a vitrine
  **Then** o nicho continua valendo para ele, mas não aparece para novas escolhas.

**Prioridade:** Must Have
**Rastreabilidade:** RN-38, RN-39

### RF-05: Pacotes

**Descrição:** o criador cadastra até 10 pacotes, cada um com título (3 a 60 caracteres), rede onde
será publicado (entre as que ele vinculou), descrição do que está incluído (10 a 500 caracteres) e
preço de referência. Ao criar, vê um lembrete de que a publicidade precisa ser identificada (#publi).

**Critérios de Aceitação:**

- **Given** um criador com o Instagram vinculado
  **When** cria um pacote com título, rede, descrição e preço de R$ 150,00
  **Then** o pacote é salvo como Ativo e aparece na prévia com "valor de referência, combinado direto
  com o criador".

- **Given** um pacote sem preço ou com preço zero
  **When** tenta salvar
  **Then** o preço é pedido e o pacote não é salvo.

- **Given** 10 pacotes cadastrados, ativos ou pausados
  **When** tenta criar outro
  **Then** a criação é recusada, com a sugestão de editar ou excluir um existente.

- **Given** uma vitrine Publicada com dois pacotes ativos
  **When** o criador pausa um
  **Then** ele sai da prévia, continua na lista do criador e pode ser reativado.

- **Given** uma vitrine Publicada com um único pacote ativo
  **When** o criador tenta pausar ou excluir esse pacote
  **Then** a ação é recusada, com a opção de pausar a vitrine antes.

- **Given** um pacote que não é mais oferecido
  **When** o criador o exclui e confirma
  **Then** ele deixa de existir para o criador e para a vitrine.

- **Given** pacotes ligados ao TikTok
  **When** o criador tenta remover o TikTok das redes
  **Then** a remoção é recusada até que esses pacotes mudem de rede ou sejam excluídos.

**Prioridade:** Must Have
**Rastreabilidade:** RN-40, RN-41, RN-42, RN-45

### RF-06: Mídia kit

**Descrição:** o criador adiciona até 6 trabalhos, cada um com o link da publicação e um título curto
(3 a 80 caracteres), e descreve seu público. Informações de público, todas opcionais e declaradas:
- faixas etárias predominantes, até duas: 13–17, 18–24, 25–34, 35–44, 45–54, 55 ou mais;
- gênero predominante: maioria mulheres, maioria homens ou equilibrado;
- até três cidades onde o público se concentra, da lista padronizada.

**Critérios de Aceitação:**

- **Given** um criador na etapa de mídia kit
  **When** adiciona o link de um Reels com título
  **Then** o trabalho aparece na prévia com o título, a rede e um acesso à publicação original.

- **Given** um link que não é de publicação do Instagram ou do TikTok, incluindo o endereço de um perfil
  **When** tenta adicionar
  **Then** o link é recusado, com exemplos do formato aceito.

- **Given** 6 trabalhos cadastrados
  **When** tenta adicionar outro
  **Then** a adição é recusada, com a sugestão de trocar um existente.

- **Given** vários trabalhos
  **When** o criador muda a ordem
  **Then** a prévia segue a nova ordem.

- **Given** um criador que pulou o mídia kit
  **When** todo o resto está completo
  **Then** ele pode publicar, e a prévia não mostra seções vazias.

- **Given** informações de público preenchidas
  **When** aparecem na prévia
  **Then** estão identificadas como informadas pelo criador.

**Prioridade:** Must Have
**Rastreabilidade:** RN-32, RN-37, RN-45, RN-46

### RF-07: Prévia

**Descrição:** a qualquer momento o criador vê a vitrine como o anunciante a verá.

**Critérios de Aceitação:**

- **Given** um rascunho incompleto
  **When** o criador abre a prévia
  **Then** vê o que já preencheu e quais partes faltam.

- **Given** seguidores informados
  **When** aparecem na prévia
  **Then** o número vem com a indicação "declarado", sem selo de conferido.

- **Given** uma pessoa que não é o dono, conectada ou não
  **When** tenta abrir a prévia
  **Then** o acesso é negado.

**Prioridade:** Must Have
**Rastreabilidade:** RN-30, RN-37, RN-41

### RF-08: Publicar, pausar e republicar

**Descrição:** com o mínimo completo, o criador publica. A vitrine fica pronta para a verificação
(CAP-003) e para a busca (CAP-004). Até essas capacidades existirem, a tela diz com clareza que
anunciantes ainda não a veem.

**Critérios de Aceitação:**

- **Given** uma vitrine com o mínimo completo, e-mail confirmado e conta ativa
  **When** o criador publica
  **Then** ela passa a Publicada e ele vê a confirmação, com o que acontece a seguir.

- **Given** uma vitrine sem foto e sem pacote
  **When** o criador tenta publicar
  **Then** ela não é publicada, e ele vê os dois itens que faltam, com acesso direto a cada um.

- **Given** uma conta com e-mail não confirmado
  **When** tenta publicar
  **Then** a publicação é recusada, com a opção de reenviar o e-mail de confirmação, e o rascunho é
  mantido.

- **Given** uma vitrine Publicada
  **When** o criador a pausa
  **Then** ela passa a Pausada, nada é perdido e ele pode continuar editando.

- **Given** uma vitrine Pausada que cumpre o mínimo
  **When** o criador a republica
  **Then** ela volta a Publicada.

- **Given** uma vitrine pausada porque os seguidores saíram da faixa
  **When** o criador tenta republicar com a maior rede ainda fora dela
  **Then** a publicação é recusada e a faixa aceita é explicada.

- **Given** uma vitrine Publicada
  **When** a conta é suspensa e depois reativada
  **Then** a vitrine fica indisponível durante a suspensão e volta a Publicada na reativação.

**Prioridade:** Must Have
**Rastreabilidade:** RN-31, RN-32, RN-33, RN-35, RN-42, RN-44, RN-47

## Experiência do Usuário

- **Entrada:** a página de boas-vindas do criador passa a levar à montagem. Depois de começar, o
  criador cai no painel da vitrine: situação, o que falta, e acesso a cada etapa e à prévia.
- **Uma tarefa por tela no celular,** com a ação principal fixa no rodapé, como no design system.
- **Salvamento por etapa.** Sair com alteração não salva pede confirmação.
- **Linguagem:** "Quanto você cobra?", não "Valor do serviço". Erros dizem o problema e a saída.
- **Declarado × conferido:** usa o componente Métrica conferida na variante "declarado". O
  verde-conferido não aparece nesta entrega.
- **Acessibilidade:** WCAG 2.2 AA. Reordenar trabalhos e ajustar a foto funcionam por teclado.
- **Telas a desenhar no Figma** antes da TechSpec: painel da vitrine, cinco etapas, formulário de
  pacote, prévia, confirmação de publicação, pausa e os avisos de mínimo quebrado.

## Decisões de Produto

| ID | Decisão | Alternativas descartadas e motivo | Impacto no PRD | Situação |
|---|---|---|---|---|
| DP-01 | Capacidade inteira, com mídia kit por links; só a foto de perfil é enviada | Galeria de imagens: aumenta o escopo. Sem mídia kit: vitrine menos convincente | RF-02, RF-06 | Confirmada em 2026-12-06 |
| DP-02 | Publicar mostra só a prévia do dono; a página pública fica na CAP-004 | Antecipar a página pública: muda o backlog | RF-07, RF-08 | Confirmada em 2026-12-06 |
| DP-03 | Porte pela maior rede | Soma: conta seguidores repetidos. Por rede: difícil de entender e filtrar | RN-34, RN-35 | Confirmada em 2026-12-06 |
| DP-04 | Mínimo: perfil completo e um pacote ativo com preço | Sem preço: o criador some do filtro. Só perfil: vitrines vazias | RN-32, RN-40 | Confirmada em 2026-12-06 |
| DP-05 | De 1 a 3 nichos, um principal | Só um: limita quem fala de dois temas | RN-39 | Confirmada em 2026-12-06 |
| DP-06 | Uma cidade-base obrigatória | Várias cidades: mais regras. UF sem município: pouco útil para o bairro | RN-38 | Confirmada em 2026-12-06 |
| DP-07 | Telefone, e-mail e site proibidos nos textos livres | Permitir: o anunciante contataria sem passe nem crédito, e a receita do modelo B some | RN-45 | Aprovada em 2026-12-06 |
| DP-08 | Edição vale na hora, e a vitrine publicada nunca fica abaixo do mínimo | Rascunho paralelo com republicação: mais complexo e sem demanda | RN-42, RN-44 | Aprovada em 2026-12-06 |
| DP-09 | Sair da faixa de seguidores pausa a vitrine | Recusar a atualização: incentiva mentir. Manter no ar: contraria D3 e D11 | RN-43 | Aprovada em 2026-12-06 |
| DP-10 | O mesmo @ pode ser declarado por mais de uma conta até a verificação | Exigir @ único: quem registrasse primeiro bloquearia o dono verdadeiro | RN-48 | Aprovada em 2026-12-06 |
| DP-11 | Limites: 10 pacotes, 6 trabalhos e os tamanhos de texto e de foto dos RF | Sem limites: vitrines longas, abuso e custo | RF-02, RF-05, RF-06 | Aprovada em 2026-12-06 |
| DP-12 | Lista inicial com 18 nichos | — | RF-04 | Aprovada em 2026-12-06 |

## Restrições Técnicas de Alto Nível

- **Armazenamento de arquivos:** é a primeira entrega da aplicação que guarda arquivo enviado. O
  desenvolvimento precisa funcionar sem a conta do R2, que ainda não foi contratada (NA16).
- **LGPD:**
  - dados pessoais novos: nome público, foto, bio, @, seguidores, cidade-base e links. Todos são
    informados pelo criador para exibição aos anunciantes;
  - metadados da foto são removidos, e a foto trocada é apagada;
  - as informações de público são agregadas e não identificam seguidores;
  - exclusão e exportação da vitrine entram no PRD de direitos do titular previsto na CAP-001.
- **Sem integração com as redes:** a plataforma não consulta Instagram nem TikTok para validar @,
  seguidores ou existência do post. A leitura das redes é da CAP-013 (Fase 2).

## Não-Objetivos (Fora de Escopo)

- Galeria de imagens ou vídeos enviados.
- Página pública, busca, sugestões e estatísticas de visita.
- Conferir se o @ existe, se é do criador ou se os seguidores são reais.
- Moderação prévia de conteúdo. O administrador reage a abuso suspendendo a conta (CAP-001).
- Pacote "a combinar", desconto, agenda e disponibilidade por data.
- YouTube e outras redes (OD10).
- Vitrine compartilhada ou gerida por agência (OD9).

## Métricas de Sucesso

| Métrica | Definição | Alvo | Prazo |
|---|---|---|---|
| Publicação | Criadores com vitrine Publicada ÷ contas de criador criadas | Linha de base no piloto; meta definida após 30 dias | 30 dias após abrir o piloto |
| Tempo até publicar | Mediana entre começar a vitrine e a primeira publicação | Linha de base no piloto | 30 dias após abrir o piloto |
| Abandono por etapa | Rascunhos parados em cada etapa ÷ rascunhos iniciados | Linha de base no piloto | 30 dias após abrir o piloto |
| Vitrines com mídia kit | Publicadas com ao menos um trabalho ÷ publicadas | Linha de base no piloto | 30 dias após abrir o piloto |
| Mínimo garantido | Vitrines Publicadas que cumprem RN-32 ÷ Publicadas | 100% | Contínuo |

Não há base histórica para metas numéricas.

## Riscos e Mitigações

- **Abandono** por formulário longo. Mitigação: etapas salvas separadamente, mídia kit opcional e
  lista do que falta.
- **Criador publica e nada acontece** enquanto CAP-003 e CAP-004 não existem. Mitigação: a tela diz
  isso com clareza; a captação começa quando a verificação estiver perto.
- **Números inflados.** Mitigação: "declarado" sempre visível; conferência na CAP-003.
- **Criador não sabe quanto cobrar** e trava no preço. Mitigação: deixar claro que é referência e pode
  mudar. Sugerir valores exigiria dados que ainda não existem.
- **Bloqueio de contato contornado** com texto disfarçado. Mitigação: RN-45 barra os casos comuns, e o
  abuso leva à suspensão.

## Questões em Aberto

| ID | Questão | Quem responde | Prazo | Impacto |
|---|---|---|---|---|
| QA-01 (OD14) | O @ e os links de posts ficam visíveis para quem ainda não pagou pelo contato? Se ficarem, o anunciante chama o criador no direct sem passe nem crédito, e RN-45 perde o efeito. Se não ficarem, ele decide pagar sem ver o conteúdo do criador | Sócios | Antes do PRD da CAP-004 | Não bloqueia a CAP-002, que guarda os dados e só os mostra ao dono. Decide a receita do modelo B e a página pública |
