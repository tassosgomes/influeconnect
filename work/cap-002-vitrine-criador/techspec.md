---
tsg_artifact: techspec
product: influeconnect
capability: CAP-002
version: 1.0
status: approved
updated: 2026-12-06
sources: work/cap-002-vitrine-criador/prd.md@1.0, work/cap-002-vitrine-criador/contracts.md@1.0
---

# TechSpec — CAP-002 Vitrine do criador

> **Escopo:** Full-stack (API .NET: módulo `Creators`; Worker; web Next.js)
> **Modo:** Pipeline + API-First
> **PRD de origem:** `work/cap-002-vitrine-criador/prd.md` (v1.0)
> **Contratos de integração:** [`contracts.md`](contracts.md) (v1.0) e [`api-contract.yaml`](api-contract.yaml) (1.0.0)
> **Data:** 2026-12-06
> **Status:** Aprovado (2026-12-06)
> **Handoff:** approved — pode alimentar o Task Creator

**Base de código:** `main` em `55342d8`, com a CAP-001 e o endurecimento dela integrados.

---

## Resumo Executivo

- **Um agregado, `Showcase`, com todas as regras.** Perfil, redes, cidade, nichos, pacotes e mídia kit vivem
  no mesmo agregado do módulo `Creators`, porque o mínimo de publicação (RN-32, RN-42) cruza todos eles.
  Porte, faixa e "o que falta" são **calculados**, nunca gravados.
- **Cada etapa é uma gravação curta e serializada por vitrine.** A gravação trava a linha da vitrine antes de
  carregar o agregado. Vale a última gravação (contrato), e duas ações simultâneas nunca deixam uma vitrine
  publicada abaixo do mínimo.
- **Foto em três passos** (ADR-005): autorização na API, `PUT` direto no armazenamento e aplicação na API, que
  valida o arquivo real, recorta, remove metadados e grava WebP.
- **Suspensão sem estado duplicado.** A situação da vitrine não muda quando a conta é suspensa. O gate já
  barra o dono, e nesta entrega ninguém mais vê a vitrine (TD-03).
- **Web no padrão da CAP-001:** Server Components leem, ações de servidor gravam. O navegador só fala direto
  com o armazenamento, para enviar a foto.
- **Trade-off principal:** um agregado único é carregado inteiro a cada gravação. Os tetos do PRD (2 redes, 3
  nichos, 10 pacotes, 6 trabalhos) deixam isso barato, e em troca nenhuma regra fica espalhada entre
  agregados nem depende de consistência eventual.

---

## Arquitetura da Solução

### Bloco Backend

**Módulo `Creators`, agregado `Showcase`:**
- **Estado:** Id (UUIDv7), `AccountId` (único, RN-30), `Status` (draft, published ou paused, RN-31), nome
  público, bio, chave e data da foto, redes (rede, @ normalizado, seguidores, data), código do município-base,
  nichos (ids e principal), pacotes (id, título, rede, descrição, preço em centavos, situação, ordem de
  criação), trabalhos (ordem, título, URL normalizada, rede), público (faixas, gênero, municípios), datas de
  criação, alteração, **primeira** e última publicação.
- **Calculados:** `Size` e `FollowersInRange` pela rede com mais seguidores (RN-34, RN-35); `Missing`, na ordem
  do enum do contrato (RN-32).
- **Invariantes no domínio:**
  - publicar exige `Missing` vazio e faixa aceita;
  - com a vitrine publicada, nenhuma operação termina com `Missing` não vazio (RN-42). A falha devolve os itens
    que faltariam, e nada é gravado;
  - exceção RN-43: redes fora da faixa numa vitrine publicada exigem confirmação e levam a `paused`;
  - um pacote só usa rede vinculada, e uma rede com pacotes (ativos ou pausados) não sai;
  - editar, pausar ou republicar repetidamente não gera evento quando nada muda.
- **Entidades de suporte:** `Niche` (id, nome, ordem, ativo) e `PhotoUpload` (id, vitrine, chave, tipo
  declarado, expiração, uso).
- **Serviço de domínio de texto sem contato** (RN-45), usado por todo texto livre. Regras na V-02.
- **Portas de aplicação:** armazenamento de fotos (autorizar envio, ler com limite, gravar, apagar, assinar
  leitura) e processamento de imagem (identificar, recortar, gerar WebP).

**Transação:** cada caso de uso abre a transação, trava a vitrine da conta (`FOR UPDATE`, o padrão de
`IAccountTransactions.LockAccountAsync`), carrega o agregado, aplica a mudança e grava agregado e outbox juntos.
**Nenhuma chamada ao armazenamento nem processamento de imagem acontece com a transação aberta** (V-06).

**`InflueConnect.Infra.Storage`** (novo, ADR-005): cliente S3 compartilhado, configurado por `Storage__*`.

**`InflueConnect.Infra.Http`** (novo, TD-02): recebe de `Accounts.Api` a conversão de `Result` em
`problem+json` e a leitura da conta no token, que o `Creators` também usa.

**Worker:** um handler do `Creators`, que apaga do armazenamento a foto substituída e o envio já usado.

### Bloco Frontend

**Rotas da web** (públicas em `{WEB_BASE_URL}`; local `http://localhost:3000`). Todas exigem conta de criador:

| Rota | Jornada |
|---|---|
| `/criador/boas-vindas` | Entrada. Com vitrine existente, redireciona para `/criador/vitrine` |
| `/criador/vitrine` | Painel por situação, publicar, pausar. Sem vitrine, redireciona para as boas-vindas |
| `/criador/vitrine/perfil` | Nome, bio, foto e ajuste do enquadramento |
| `/criador/vitrine/redes` | Redes e porte |
| `/criador/vitrine/cidade-nichos` | Cidade-base e nichos |
| `/criador/vitrine/pacotes`, `/pacotes/novo`, `/pacotes/[id]` | Lista, criação e edição |
| `/criador/vitrine/midia-kit` | Trabalhos e público |
| `/criador/vitrine/previa` | Vitrine como o anunciante verá |

O matcher de `web/src/proxy.ts` já protege `/criador/*`. Nenhum link dessas rotas é enviado por e-mail.

**Estado:**
- a vitrine vem sempre de `getMyShowcase`, no servidor, sem cache. Não há estado global no cliente;
- formulários usam ações de servidor, que traduzem cada `code` do contrato numa mensagem em pt-BR. A tela não
  recalcula porte, faixa nem mínimo: mostra `size`, `followersInRange` e `missing`;
- o ajuste da foto (posição e tamanho) é estado local até "Usar esta foto". O recorte é enviado em pixels da
  imagem já orientada, que é como o navegador a mede;
- sair de uma etapa com alteração não salva pede confirmação, em link interno e ao fechar a aba;
- a foto é exibida direto da URL assinada, **sem o otimizador de imagens do Next.js**: ele guardaria no servidor da web
  uma cópia de um arquivo privado, que sobreviveria à troca da foto.

**Navegação entre etapas:** em rascunho, "Salvar e continuar" leva à próxima etapa. Com a vitrine publicada ou
pausada, o botão é "Salvar" e volta ao painel.

**Acessibilidade exigida:** botões só com ícone têm nome acessível ("Mover para a esquerda", "Mais ações de 1
Reels no seu espaço"); diálogos prendem o foco e o devolvem ao gatilho; menus usam setas, Enter e Esc; nichos e
faixas são caixas de seleção reais; mudança de porte e de ordem é anunciada.

#### Referência visual

Figma: https://www.figma.com/design/KMYhJZAQzJQ3gqL4eq5IdM, página "Telas · CAP-002". Exportados em 1x para
`design/`. Todas as telas têm 390px de largura. As regras de componente estão no `DESIGN.md`. O layout acima de
768px não foi desenhado: use a mesma coluna, centralizada, com largura máxima de 560px.

| Fatia | Tela / estado | Referência | Cenário |
|---|---|---|---|
| V-01 | Boas-vindas | `design/boas-vindas.png` (65:1303) | Criador sem vitrine em `/criador/boas-vindas` |
| V-01 | Painel, rascunho | `design/painel-rascunho.png` (54:44) | Perfil e redes prontos |
| V-02 | Perfil | `design/perfil.png` (54:116) | Nome, bio e foto salvos |
| V-02 | Perfil com erros | `design/perfil-erros.png` (54:160) | Bio com "21 90000-0000"; a parte da foto é da V-06 |
| V-02 | Sair sem salvar | `design/perfil-sair-sem-salvar.png` (55:1863) | Bio alterada e toque em Voltar |
| V-03 | Redes | `design/redes.png` (54:255) | 8.720 no Instagram e 12.430 no TikTok |
| V-03 | Fora da faixa, em rascunho | `design/redes-fora-da-faixa.png` (54:321) | Só Instagram, com 870 |
| V-04 | Cidade e nichos | `design/cidade-nichos.png` (54:378) | Três nichos, Gastronomia principal |
| V-05 | Sem pacotes | `design/pacotes-vazio.png` (65:1324) | Vitrine sem pacote |
| V-05 | Lista | `design/pacotes.png` (54:469) | Dois ativos e um pausado |
| V-05 | Novo pacote, erro de preço | `design/pacote-novo.png` (54:545) | Preço zero |
| V-05 | Menu e exclusão | `design/pacotes-menu.png` (55:1739), `design/pacotes-excluir.png` (55:1832) | "Mais ações"; depois Excluir |
| V-05 | Rede com pacotes | `design/redes-rede-com-pacotes.png` (65:1524) | Remover o TikTok com um pacote ligado |
| V-06 | Ajustar foto | `design/perfil-ajustar-foto.png` (54:225) | Foto válida escolhida |
| V-07 | Mídia kit vazio | `design/midia-kit-vazio.png` (65:1344) | Sem trabalhos nem público |
| V-07 | Mídia kit | `design/midia-kit.png` (55:425), `design/midia-kit-menu.png` (65:1572) | Três trabalhos; menu do primeiro |
| V-07 | Link recusado | `design/midia-kit-link-recusado.png` (55:525) | Link de um perfil |
| V-08 | Prévia | `design/previa.png` (55:564), `design/previa-incompleta.png` (55:1661) | Rascunho completo; rascunho sem cidade, nicho e pacote |
| V-09 | Painel por situação | `design/painel-pronta.png` (65:1376), `design/painel-itens-faltando.png` (55:685), `design/painel-email-pendente.png` (55:736), `design/painel-publicada.png` (55:833), `design/painel-pausada-pelo-criador.png` (55:1591) | Uma conta em cada situação |
| V-09 | Confirmação e pausa | `design/publicada-confirmacao.png` (55:808), `design/pausar-dialogo.png` (55:900) | Publicar; pausar |
| V-09 | Prévia e perfil com vitrine publicada | `design/previa-publicada.png` (65:1675), `design/perfil-vitrine-publicada.png` (65:1412) | Vitrine publicada |
| V-10 | Último pacote ativo | `design/pacotes-ultimo-ativo.png` (55:1003) | Publicada com um pacote ativo; pausar |
| V-10 | Única rede | `design/redes-unica-rede.png` (65:1450) | Publicada com uma rede; remover |
| V-10 | Sair da faixa | `design/redes-vai-sair-da-faixa.png` (55:1089), `design/painel-pausada-fora-da-faixa.png` (55:1168) | Publicada; TikTok com 120.000 |

---

## Mapa de Fatias Verticais

### V-01: Criador começa e retoma a vitrine

- **Cobre:** RF-01, RN-01, RN-30, RN-31.
- **Entrada / gatilho:** `/criador/boas-vindas` → `startShowcase`; `/criador/vitrine` → `getMyShowcase`.
- **Processamento:**
  - `Creators` ganha o grupo `/showcases/me` com a policy de criador, recebida do host como o `Accounts` já faz
    com a de admin. Papel errado recebe `CREATORS_FORBIDDEN`;
  - `startShowcase` cria o rascunho. Vitrine existente responde `409`, inclusive em dois toques simultâneos
    (índice único em `AccountId`). A web trata o `409` como "já começou" e segue;
  - a resposta já traz todos os campos do contrato, vazios, com `missing` completo;
  - a web separa a moldura da área do criador do título e do aviso de e-mail que hoje são fixos em `AccountArea`;
  - entram aqui a `Infra.Http` (TD-02) e as extensões `errors` e `missing` no erro de `Result` (TD-04).
- **Saída observável:** `201` com rascunho; painel com as cinco etapas e o que falta.
- **Evidência / checkpoint:** testes de integração para `201`, `409`, `404`, `401` e `403` (anunciante, admin,
  suspenso, termos pendentes) com os `code` do contrato; corrida de duas criações; teste de que a vitrine de uma
  conta nunca aparece para outra. Cenário manual: começar, sair, entrar em outro navegador e reencontrar o painel.
- **Bloqueado por:** Nenhum.

### V-02: Criador salva nome público e bio

- **Cobre:** RF-02 (nome e bio), RN-45.
- **Entrada / gatilho:** `/criador/vitrine/perfil` → `saveShowcaseProfile`.
- **Processamento:**
  - espaços nas pontas são removidos e os limites contam caracteres visíveis, na API e no contador da tela;
  - **texto sem contato.** São recusados:
    - **e-mail:** algo@domínio.tld;
    - **site:** `http://`, `https://`, `www.` ou palavra.tld com TLD conhecido (`com`, `br`, `net`, `org`, `me`,
      `link`, `bio`, `app`, `io`, `site`, `online`, `shop`, `store`);
    - **telefone:** DDD mais 8 ou 9 dígitos, com ou sem `+55`, parênteses, espaço, ponto e hífen; ou celular de 9
      dígitos iniciado por 9;
  - **não** são recusados: `@perfil`, preço ("R$ 1.500"), intervalo de anos ("2024-2025"), quantidade ("10.000
    seguidores") e horário;
  - o erro traz, por campo, o trecho encontrado. O trecho vai só na resposta, nunca em log ou trace.
- **Saída observável:** `200` e etapa Perfil atualizada; `422 CREATORS_CONTACT_INFO_NOT_ALLOWED` com o trecho.
- **Evidência / checkpoint:** testes unitários de tabela com os casos recusados e aceitos acima; integração com os
  limites 1/2/60/61 e 19/20/300/301; nenhum log contém a bio.
- **Bloqueado por:** V-01.

### V-03: Criador informa as redes e vê o porte

- **Cobre:** RF-03 (rascunho), RN-34, RN-35, RN-36, RN-37, RN-48.
- **Entrada / gatilho:** `/criador/vitrine/redes` → `saveShowcaseNetworks`.
- **Processamento:**
  - o @ aceita `@nome`, `nome` e a URL do perfil (com ou sem `https`, `www`, barra final e query). É guardado em
    minúsculas e sem `@`. Formatos: Instagram, 1 a 30 de letras, números, `.` e `_`; TikTok, 2 a 24;
  - a lista enviada substitui a atual; lista vazia é aceita em rascunho;
  - o porte usa a maior rede, sem somar. Fora da faixa, `size` é nulo e o rascunho é salvo;
  - o mesmo @ em outra vitrine é aceito;
  - mudança de @ ou de seguidores gera `vitrine.rede_alterada`. Salvar igual não gera nada.
- **Saída observável:** `200` com `size` e `followersInRange`; aviso de faixa quando for o caso.
- **Evidência / checkpoint:** testes de domínio nos limites 999, 1.000, 9.999, 10.000, 100.000 e 100.001; 8.000 +
  30.000 = micro; as três formas do @; rede repetida; evento gravado só quando muda.
- **Bloqueado por:** V-01.

### V-04: Criador escolhe cidade-base e nichos

- **Cobre:** RF-04, RN-38, RN-39.
- **Entrada / gatilho:** `/criador/vitrine/cidade-nichos` → `listCreatorNiches`, `listStates`,
  `listMunicipalities`, `saveShowcasePositioning`.
- **Processamento:**
  - migração com a lista inicial (abaixo). A lista muda por migração de dados, sem tela;
  - um nicho inativo é recusado para quem não o tem e continua valendo para quem já o usa;
  - trocar a UF limpa o município na tela.
- **Saída observável:** `200` com cidade e nichos por extenso.
- **Evidência / checkpoint:** integração com município inexistente, quarto nicho (`400`), principal ausente com dois
  nichos, principal fora da lista, nicho inativo novo e nicho inativo mantido.
- **Bloqueado por:** V-01.

| id | Nome | id | Nome |
|---|---|---|---|
| `food` | Gastronomia | `music-dance` | Música e dança |
| `fashion` | Moda | `humor` | Humor |
| `beauty` | Beleza e autocuidado | `tech-games` | Tecnologia e games |
| `fitness` | Fitness e esportes | `education-career` | Educação e carreira |
| `wellness` | Bem-estar | `finance-business` | Finanças e negócios |
| `parenting` | Maternidade e família | `pets` | Pets |
| `home-decor` | Casa e decoração | `automotive` | Automotivo |
| `travel` | Viagem e turismo | `arts-crafts` | Arte e artesanato |
| `entertainment` | Entretenimento e cultura pop | `local-life` | Vida na cidade e dicas locais |

### V-05: Criador mantém os pacotes

- **Cobre:** RF-05 (rascunho), RN-40, RN-41, RN-45.
- **Entrada / gatilho:** `/criador/vitrine/pacotes*` → `createPackage`, `updatePackage`, `pausePackage`,
  `reactivatePackage`, `deletePackage`.
- **Processamento:**
  - limite de 10 contando pausados, garantido sob a trava da vitrine;
  - a rede precisa estar vinculada. Remover em Redes uma rede com pacotes responde `CREATORS_NETWORK_IN_USE`, e a
    tela nomeia os pacotes a partir da vitrine já carregada;
  - o campo de preço aceita `150`, `150,00` e `R$ 1.500,00`, e a ação de servidor envia centavos. A exibição omite
    os centavos quando são zero;
  - pausar e reativar são idempotentes. A exclusão é física, porque nada referencia pacotes ainda;
  - pacote de outra conta responde igual a inexistente.
- **Saída observável:** pacote criado como ativo; lista, menu e diálogos.
- **Evidência / checkpoint:** integração de cada operação e `code`; décimo primeiro pacote em duas requisições
  simultâneas; pacote alheio; teste da conversão de preço.
- **Bloqueado por:** V-03 (a rede do pacote vem das redes vinculadas).

### V-06: Criador envia e enquadra a foto

- **Cobre:** RF-02 (foto).
- **Entrada / gatilho:** Perfil → `createPhotoUpload` → `PUT` no armazenamento → `applyShowcasePhoto`.
- **Processamento:**
  - **Autorização:** recusa tipo e tamanho declarados fora do limite, grava `PhotoUpload` (10 minutos, uso único) e
    assina o `PUT` com o `Content-Type`. Limite de 10 autorizações por minuto por conta;
  - **Tela:** confere tipo, tamanho e dimensões antes de enviar, mostra o progresso e trata a falha do `PUT` com
    "Tentar de novo", que pede outra autorização;
  - **Aplicação:** o envio precisa ser da mesma vitrine, não usado e não expirado. A API lê no máximo 5 MB + 1
    byte, identifica o formato **pelo conteúdo**, recusa mais de 50 megapixels antes de decodificar, aplica a
    orientação, mede (mínimo de 400 × 400), valida o recorte, recorta, reduz para no máximo 1080 × 1080 e gera um
    WebP novo. Como o arquivo é recriado a partir dos pixels, nenhum metadado passa;
  - de uma imagem animada, usa o primeiro quadro;
  - **ordem, sem trava durante o trabalho demorado:**
    1. confere o envio, lê, processa e grava o objeto novo, tudo **fora** da transação;
    2. abre a transação, trava a vitrine, **confere de novo** que o envio não foi usado nem expirou, troca a chave,
       marca o envio como usado e grava `vitrine.foto_substituida`;
    3. se o passo 2 recusar ou falhar, apaga o objeto novo. Em duas aplicações simultâneas do mesmo envio, só uma vence;
  - a chave final deriva do id do envio e de um sufixo por tentativa, e é registrada no `PhotoUpload` **antes** de
    gravar o objeto. Assim, uma queda da API entre gravar e confirmar não deixa foto sem dono;
  - o Worker apaga a foto antiga e o envio. Apagar o que não existe é sucesso;
  - **limpeza diária no Worker:** para cada `PhotoUpload` expirado há mais de 1 dia, apaga os objetos registrados que
    não são a foto atual de nenhuma vitrine e remove a linha;
  - `getMyShowcase` devolve a foto com URL assinada de leitura válida por 1 hora.
- **Saída observável:** foto quadrada na etapa e no painel; erro que diz qual limite falhou, com a foto anterior
  intacta.
- **Evidência / checkpoint:** integração com MinIO em Testcontainers: JPG, PNG e WebP válidos; texto renomeado para
  `.jpg`; arquivo maior que o declarado; 399 × 400; foto com orientação EXIF 6 recortada no lugar certo; foto com GPS
cujo resultado não tem EXIF nem XMP; envio de outra conta, expirado e repetido; objeto antigo apagado pelo handler;
  duas aplicações simultâneas do mesmo envio; outra etapa salva enquanto uma foto lenta é processada, sem esperar por
  ela; objeto gravado sem confirmação apagado pela limpeza, sem tocar na foto atual.
  Cenário manual no Compose: foto de celular na vertical, enviada pelo navegador.
- **Bloqueado por:** V-02.

### V-07: Criador monta o mídia kit

- **Cobre:** RF-06, RN-45, RN-46.
- **Entrada / gatilho:** `/criador/vitrine/midia-kit` → `saveShowcaseMediaKit`.
- **Processamento:**
  - **links aceitos,** só `https` (o esquema é acrescentado se faltar) e sem porta nem credenciais:
    - `instagram.com`: `/p/…`, `/reel/…`, `/reels/…`, `/tv/…`, também com o perfil antes (`/perfil/reel/…`);
    - `tiktok.com`: `/@perfil/video/…`, `/@perfil/photo/…`, `/t/…`;
    - `vm.tiktok.com` e `vt.tiktok.com`, os links curtos que o app gera ao compartilhar;
  - a query é descartada, porque traz identificador de quem compartilhou;
  - a API não acessa o link;
  - cada adição, edição, exclusão ou movimento na lista de trabalhos salva o bloco inteiro na hora. O público é
    salvo pelo botão da tela;
  - "Mover para cima" e "Mover para baixo" mantêm o foco no item e anunciam a nova posição.
- **Saída observável:** trabalhos na ordem escolhida; `CREATORS_WORK_URL_NOT_SUPPORTED` com exemplos.
- **Evidência / checkpoint:** testes de tabela dos links aceitos e recusados, incluindo `instagram.com.exemplo.com`,
  `javascript:`, perfil e `http` com porta; ordem preservada; sétimo trabalho (`400`); limpar tudo.
- **Bloqueado por:** V-01.

### V-08: Criador vê a prévia

- **Cobre:** RF-07, RN-30, RN-37, RN-41.
- **Entrada / gatilho:** `/criador/vitrine/previa` → `getMyShowcase`.
- **Processamento:**
  - mostra só pacotes ativos e omite seções vazias. O nicho principal vem primeiro, e as redes, da maior para a menor;
  - seguidores usam a Métrica conferida na variante "declarado"; o público traz "Informado pelo criador";
  - os links de trabalho abrem em nova aba com `rel="noopener noreferrer nofollow"`;
  - a apresentação é um componente que recebe a vitrine pronta, sem buscar dados, para a CAP-004 reaproveitar.
- **Saída observável:** a vitrine como o anunciante verá; com `missing` não vazio, o aviso com o que falta.
- **Evidência / checkpoint:** cenário manual das três referências visuais; a rota sem sessão vai para `/entrar`, e com
  conta de anunciante vai para a área dele.
- **Bloqueado por:** V-04, V-05, V-06, V-07.

### V-09: Criador publica, pausa e republica

- **Cobre:** RF-08, RN-31, RN-32, RN-33, RN-35, RN-44, RN-47.
- **Entrada / gatilho:** painel e prévia → `publishShowcase`, `pauseShowcase`.
- **Processamento:**
  - `publishShowcase` confere, nesta ordem: e-mail confirmado (`IAccountsModuleContract.GetAccessStateAsync`, resposta
    `403 ACCOUNTS_EMAIL_NOT_CONFIRMED`), mínimo e faixa;
  - grava a primeira publicação uma única vez e a última a cada publicação;
  - publicar e pausar geram `vitrine.publicada` e `vitrine.pausada`. Gravar uma etapa de vitrine publicada gera
    `vitrine.atualizada`. Repetir uma ação não gera nada;
  - o painel escolhe título, aviso e ação principal pela situação, por `missing`, por `followersInRange` e pela
    confirmação de e-mail;
  - a tela de confirmação diz que anunciantes ainda não veem as vitrines.
- **Saída observável:** situação nova; confirmação; itens que faltam, com acesso direto a cada um.
- **Evidência / checkpoint:** integração de cada item de `missing`; e-mail pendente; faixa; idempotência; suspender e
  reativar a conta e encontrar a vitrine na mesma situação. Teste ponta a ponta da jornada inteira pela API: começar,
  completar e publicar.
- **Bloqueado por:** V-08.

### V-10: A vitrine publicada nunca fica abaixo do mínimo

- **Cobre:** RN-42, RN-43; critérios de vitrine publicada de RF-03 e RF-05.
- **Entrada / gatilho:** Redes e Pacotes de uma vitrine publicada.
- **Processamento:**
  - pausar ou excluir o último pacote ativo e remover a única rede respondem
    `CREATORS_PUBLISHED_MINIMUM_REQUIRED`. A tela oferece "Pausar vitrine", que chama `pauseShowcase` e volta à tela,
    sem repetir a ação sozinha;
  - levar a maior rede para fora da faixa responde `409`. Com `confirmPause`, grava, pausa e gera
    `vitrine.rede_alterada` e `vitrine.pausada` na mesma transação;
  - a avaliação do mínimo fica num ponto só do agregado, chamado por toda mutação.
- **Saída observável:** diálogos de mínimo quebrado e de confirmação; painel "Pausada" com o motivo, derivado de
  `followersInRange`.
- **Evidência / checkpoint:** teste de domínio que percorre **todas** as mutações do agregado com a vitrine publicada;
  duas pausas simultâneas dos dois últimos pacotes ativos, em que só uma vence; `409` sem gravação parcial.
- **Bloqueado por:** V-09.

---

## Contratos e Fronteiras

### Mapeamento do contrato de API

Todas as operações ficam no módulo `Creators`.

| operationId | Fatia |
|---|---|
| `startShowcase`, `getMyShowcase` | V-01 |
| `saveShowcaseProfile` | V-02 |
| `saveShowcaseNetworks` | V-03, V-10 |
| `saveShowcasePositioning`, `listCreatorNiches` | V-04 |
| `createPackage`, `updatePackage`, `pausePackage`, `reactivatePackage`, `deletePackage` | V-05, V-10 |
| `createPhotoUpload`, `applyShowcasePhoto` | V-06 |
| `saveShowcaseMediaKit` | V-07 |
| `publishShowcase`, `pauseShowcase` | V-09 |

### Eventos internos do `Creators` (outbox, sem broker)

No projeto `InflueConnect.Creators.Contracts`, com tipo `vitrine.<evento>.v1`. **Payload só com identificadores**,
sem nome, @ ou seguidores. Quem consome busca o estado atual pela fachada.

| Evento | Payload | Produzido em | Consumidores nesta entrega | Visibilidade |
|---|---|---|---|---|
| `vitrine.publicada.v1` | `showcaseId`, `accountId` | V-09 | — | Público (CAP-004) |
| `vitrine.pausada.v1` | `showcaseId`, `accountId` | V-09, V-10 | — | Público (CAP-004) |
| `vitrine.atualizada.v1` | `showcaseId`, `accountId` | V-09 | — | Público (CAP-004) |
| `vitrine.rede_alterada.v1` | `showcaseId`, `accountId`, `network` | V-03 | — | Público (CAP-003) |
| `vitrine.foto_substituida.v1` | chaves dos objetos a apagar | V-06 | `Creators` (Worker) | Interno do módulo |

Os eventos públicos precisam ser registrados no `IntegrationEventRegistry` mesmo sem consumidor. Sem registro, o
despachante emite um aviso por evento. Eles são marcados como processados antes de a CAP-003 e a CAP-004 existirem,
então essas capacidades fazem uma carga inicial a partir do `Creators`, como o baseline prevê para projeções.

### Percurso de dados pessoais e credenciais

| Dado | Criado | Trafega / copiado | Persistido | Descartado |
|---|---|---|---|---|
| Nome público, bio, @, seguidores, cidade, links, público | Navegador | Next → API | `creators` | PRD de direitos do titular |
| Trecho recusado por RN-45 | API | Só no corpo da resposta | Não | Fim da requisição |
| Foto original, com metadados | Aparelho | Navegador → `uploads/` no armazenamento | Até ser aplicada | Worker; regra de 1 dia no bucket |
| Foto processada | API | Armazenamento privado → navegador | `creators/photos/` | Worker, ao ser substituída |
| URLs assinadas | API | API → Next → navegador | Não | 10 min (envio) e 1 h (leitura) |

Nenhum log, trace ou evento leva corpo de requisição, @, texto livre ou URL assinada. A instrumentação de HTTP do
cliente S3 registra a chamada sem a query.

### Interfaces entre módulos

- **`IAccountsModuleContract.GetAccessStateAsync`** (existente): consumida pelo `Creators` na V-09. O `Accounts` já
  depende de `Creators.Contracts`, e o `Creators` passa a depender de `Accounts.Contracts`. Os dois projetos de
  contrato não se referenciam, então não há ciclo.
- **`ICreatorsModuleContract`**: não muda. A leitura da vitrine por CAP-003 e CAP-004 é definida por elas.

### Configuração

| Variável | Uso |
|---|---|
| `Storage__Endpoint`, `Storage__AccessKeyId`, `Storage__SecretAccessKey`, `Storage__FilesBucket` | Já mapeadas no Compose; passam a ser obrigatórias na API e no Worker |
| `Storage__PublicEndpoint` | **Nova.** Endereço que o navegador alcança, usado na assinatura. No R2 é igual ao `Endpoint` |

O bucket aceita `PUT` e `GET` com `Content-Type` a partir de `WEB_BASE_URL`, e expira `uploads/` em 1 dia. No Compose,
um serviço de inicialização cria o bucket do MinIO com essas regras.

---

## Arquivos a Modificar e a Referenciar

### A modificar

| Caminho | Fatia | Alteração |
|---|---|---|
| `src/InflueConnect.Api/Extensions/ModulesExtensions.cs` | V-01 | Passar a policy de criador ao `MapCreatorsModule` |
| `src/Modules/Creators/InflueConnect.Creators.Api/Extensions/CreatorsModuleExtensions.cs` | V-01 em diante | Registrar repositório, portas, eventos e endpoints |
| `src/Modules/Accounts/InflueConnect.Accounts.Api/ApiModels/Responses/ResultExtensions.cs` e `Authorization/AccountSubject.cs` | V-01 | Mover para `InflueConnect.Infra.Http` e ajustar os usos no `Accounts` e no host |
| `src/InflueConnect.SharedKernel/Results/Error.cs` | V-01 | Extensões opcionais `errors` e `missing` |
| `tests/InflueConnect.ArchitectureTests/ProjectArchitecture.cs` | V-01, V-06 | Incluir os projetos novos |
| `src/InflueConnect.Api/Extensions/RateLimitingExtensions.cs` | V-06 | Política por conta e `code` `TOO_MANY_REQUESTS` nessa rota |
| `Directory.Packages.props` | V-06 | `AWSSDK.S3`, `SkiaSharp`, `SkiaSharp.NativeAssets.Linux.NoDependencies`, `Testcontainers.Minio` |
| `docker-compose.yml`, `.env.example`, `deploy/docker-compose.deploy.yml`, `deploy/.env.deploy.example` | V-06 | MinIO local; `Storage__*` obrigatórias e `Storage__PublicEndpoint` |
| `docs/foundation/plataforma.md` | V-06 | CORS e ciclo de vida do bucket de arquivos |
| `web/src/app/accounts-api.ts` | V-01, V-05 | `missing` no tipo do problema; método `DELETE` |
| `web/src/app/account-area.tsx`, `web/src/app/criador/boas-vindas/page.tsx` | V-01 | Moldura sem título fixo; entrada da vitrine |
| `web/next.config.ts` | V-01 | `Cache-Control: private, no-store` em `/criador/*` |

### A referenciar (não alterar)

| Caminho | Por que consultar |
|---|---|
| `src/Modules/Accounts/InflueConnect.Accounts.Application/UseCases/Accounts/SaveAdvertiserProfile/` | Caso de uso com trava, validação e `Result` |
| `src/Modules/Accounts/InflueConnect.Accounts.Api/Extensions/AccountsEmailExtensions.cs` | Registro de eventos e handlers |
| `src/Modules/Creators/InflueConnect.Creators.Infra.Data/Queries/RegionQueries.cs` | Consulta de municípios |
| `web/src/app/anunciante/perfil/` | Formulário com UF e município, ação de servidor e tratamento de `code` |
| `DESIGN.md` | Componentes, foco e regras de cor |
| `.claude/skills/dotnet/` | Padrão do time |

---

## Análise de Impacto

| Componente | Tipo | Impacto e risco | Ação requerida |
|---|---|---|---|
| Módulo `Accounts` | Modificado | Dois tipos mudam de projeto. Comportamento idêntico | Suíte da CAP-001 verde sem alterar asserções |
| Schema `creators` | Novo conteúdo | Tabelas da vitrine, nichos e envios | Migração do módulo |
| Compose, CI e deploy | Modificado | Um container a mais e variáveis obrigatórias. **Todo merge na `main` publica na homologação** (`DEPLOY_ENABLED`), e sem `Storage__*` a API e o Worker não iniciam | Bucket, CORS, ciclo de vida e `Storage__*` prontos na homologação **antes do merge** da CAP-002. O Compose de deploy usa `${VAR:?}` nelas, para falhar antes de trocar os containers |
| Imagens da API e do Worker | Modificado | Biblioteca nativa de imagem na API | Teste que processa uma foto dentro da imagem publicada |
| CAP-003 e CAP-004 | Consumidores futuros | Dependem dos eventos e do agregado | Mudar um evento público passa a ser mudança de contrato |

---

## Riscos e Preocupações

| Preocupação | Local (`arquivo:linha`) | Impacto | Mitigação |
|---|---|---|---|
| A conversão de erro e a leitura da conta são internas do `Accounts` | `src/Modules/Accounts/InflueConnect.Accounts.Api/ApiModels/Responses/ResultExtensions.cs:8`; `Authorization/AccountSubject.cs:5` | O `Creators` não pode referenciá-las (`ModuleBoundaryTest`) e acabaria copiando | TD-02, na V-01 |
| O erro de `Result` só leva `code` e mensagem | `src/InflueConnect.SharedKernel/Results/Error.cs:3` | `errors` e `missing` do contrato não chegariam ao cliente | TD-04, na V-01 |
| `code` fixo no limite de requisições | `src/InflueConnect.Api/Extensions/RateLimitingExtensions.cs:27` | Responderia `CREATORS_TOO_MANY_ATTEMPTS`, fora do contrato | V-06 |
| Campo inválido no JSON usa lista fixa de nomes da CAP-001 | `src/InflueConnect.Api/ExceptionHandlers/GlobalExceptionHandler.cs:122` | Erro de tipo em campo da vitrine aparece como `body` | Aceito: o contrato não fixa a chave, e a tela valida antes. Não ampliar a lista |
| Evento sem tipo registrado gera aviso | `src/InflueConnect.Infra.Persistence/Outbox/InProcessIntegrationEventDispatcher.cs:20` | Um aviso no log por publicação | Registrar os eventos públicos na fatia que os cria |
| Título e aviso fixos na área logada | `web/src/app/account-area.tsx:38` | Telas da vitrine com dois títulos | V-01 |
| A URL assinada não limita o tamanho enviado | `InflueConnect.Infra.Storage` (a criar) | Uma conta poderia encher o bucket por até 1 dia | Limite por conta, leitura limitada, expiração. **Incerto:** se o R2 aceita `Content-Length` assinado; conferir na V-06 e usar se aceitar |
| Decodificar imagem de terceiros | Porta de processamento (a criar) | Consumo de memória ou falha nativa | Formato pelo conteúdo, teto de 50 megapixels antes de decodificar e no máximo 2 processamentos simultâneos |
| RN-45 por padrão de texto | Serviço de domínio (a criar) | Contorno por texto disfarçado; recusa indevida | Casos de tabela na V-02; abuso leva à suspensão (PRD) |
| Cores e medidas da web divergem do `DESIGN.md` | `web/src/app/globals.css:9` (`--action: #b5360a`; o sistema usa `#D2410C`) | Telas novas herdariam os valores antigos | As telas da CAP-002 seguem o `DESIGN.md`. A V-01 corrige só os tokens globais de que precisa; o resto fica para a conferência da CAP-001 |

---

## Decisões Técnicas

- **TD-01 — Um agregado com trava por vitrine.**
  - Racional: RN-42 cruza pacotes, redes e perfil, e o editor é um só.
  - Trade-offs: gravações da mesma vitrine são serializadas.
  - Rejeitadas: pacote como agregado próprio (o mínimo viraria regra eventual); versão otimista com `409` (contraria
    "vale a última gravação", do contrato).

- **TD-02 — Projeto compartilhado `InflueConnect.Infra.Http`** para a conversão de `Result` em `problem+json` e a
  leitura da conta no token.
  - Racional: é o segundo módulo com endpoints autenticados, e os próximos também vão precisar.
  - Trade-offs: mexe em arquivos da CAP-001, sem mudar comportamento.
  - Rejeitadas: copiar para o `Creators` (duas regras de erro); colocar no `SharedKernel` (ele não depende de ASP.NET).

- **TD-03 — A suspensão da conta não altera a vitrine, e os eventos `contas.conta_suspensa` e
  `contas.conta_reativada` não são consumidos nesta entrega.**
  - Racional: RN-47 pede indisponibilidade "na hora" e volta à mesma situação. O gate já barra o dono na requisição
    seguinte, e só o dono acessa a vitrine. Copiar o estado criaria atraso do outbox e risco de divergir.
  - **Diferença para o PRD:** ele lista esses eventos como consumidos. O comportamento da RN-47 é cumprido sem eles. A
    CAP-004, que expõe a vitrine, decide entre consumir os eventos e consultar a fachada do `Accounts`.

- **TD-04 — Extensões `errors` e `missing` no `Error` do `SharedKernel`,** opcionais e preenchidas pelo domínio.
  - Rejeitada: lançar exceção para carregar os dados (o padrão do time usa `Result` para regra de negócio).

- **TD-05 — SkiaSharp para processar a foto.**
  - Racional: licença MIT, lê JPG, PNG e WebP, informa dimensões e orientação sem decodificar, e tem pacote Linux sem
    dependência de sistema.
  - Trade-offs: biblioteca nativa na imagem da API, e a orientação é aplicada por nós.
  - Rejeitada: ImageSharp, que desde a versão 4 exige chave de licença no build.

- **TD-06 — A foto é processada na própria requisição,** e não no Worker.
  - Racional: o criador precisa do erro na hora, e o arquivo tem teto de 5 MB.
  - Trade-offs: CPU na API, limitada a 2 processamentos simultâneos.

- **TD-07 — Links curtos do TikTok são aceitos sem resolver o destino.**
  - Racional: é o que o app gera ao compartilhar, e a entrega não acessa as redes.
  - Trade-offs: um link curto de perfil passaria. A verificação e a suspensão cobrem o abuso.

---

## Verificação

- **Cenários críticos não óbvios:**
  - duas ações simultâneas que, juntas, quebrariam o mínimo (V-10) ou o limite de pacotes (V-05);
  - falha do banco depois de gravar a foto nova: a antiga continua e a nova é apagada;
  - orientação EXIF com recorte: o quadrado que a pessoa viu é o que fica;
  - nenhuma rota devolve dado de outra conta.
- **Dados ou ambiente especiais:**
  - MinIO em Testcontainers e no Compose, com a imagem que `scripts/backup/test-backup-restore.sh:12` já usa;
  - fotos de teste **geradas** no próprio teste (dimensões, EXIF, GPS), sem foto de pessoa no repositório;
  - cenário manual: `docker compose up`, conta de criador com e-mail confirmado pelo arquivo em `.mail-outbox/`.
- **Observabilidade além do padrão:**
  - contadores `creators.showcases_started`, `creators.showcases_published` (primeira vez ou republicação),
    `creators.showcases_paused` (pelo criador ou por faixa) e `creators.photo_uploads` (resultado);
  - as métricas do PRD (tempo até publicar, abandono por etapa, mídia kit) saem de consulta ao banco, pelas datas e por
    `missing`, sem tela nesta entrega.
- **Verificação dos contratos:** testes de integração conferem status e `code` de cada `operationId`; o CI já roda o
  lint do `api-contract.yaml`.

---

## Questões em Aberto

Não bloqueiam a implementação:

- [ ] Bucket do R2 para a homologação (NA16). Quem responde: sócios. **Bloqueia o merge da CAP-002,** porque o deploy é
  automático (ver Análise de Impacto). O desenvolvimento e os testes usam MinIO.
- [ ] Visibilidade do @ e dos links antes do pagamento (OD14). Quem responde: sócios. Impacto: a CAP-004.

---

## Architecture Decision Records

- [ADR-001](../../docs/adr/adr-001.md): monólito modular, fachada e outbox. **Conforme.**
- [ADR-003](../../docs/adr/adr-003.md): identidade na API e cookie na web. **Conforme.**
- [ADR-004](../../docs/adr/adr-004.md): containers em VPS, sem dependência de provedor. **Conforme.**
- [ADR-005](../../docs/adr/adr-005.md): **nova, Accepted.** Arquivos por URL assinada, processados pela API antes do uso.
