# Plataforma de Deploy — InflueConnect (VPS + Cloudflare + GHCR)

> Documento operacional da plataforma de deploy preparada na branch `chore/plataforma` conforme o
> [Baseline Arquitetural](../product/architecture-baseline.md) e a [ADR-002](../adr/adr-002.md).
>
> **Estado atual (2026-12-06), conforme a [ADR-004](../adr/adr-004.md):**
> - **Servidor de desenvolvimento/homologação contratado e endurecido:** VPS **Contabo**
>   (Ubuntu 24.04, 6 vCPU, 11 GiB, região Europa). Já tem usuário `deploy`, SSH só por chave com
>   root bloqueado, UFW + DOCKER-USER (80/443 só do Cloudflare), fail2ban, Docker, a estrutura em
>   `/opt/influeconnect` e os arquivos de ambiente (600). Detalhes e reversão em §6.1.
> - **Produção:** provedor ainda não contratado (a Hostinger exige compromisso de 24 meses). Os
>   registros DNS de produção (`@`, `www`, `api`) só são criados quando houver servidor de produção.
> - A automação de deploy continua **desligada** (`DEPLOY_ENABLED`) até domínio, certificado de
>   origem, contas externas e segredos do GitHub existirem.

---

## 1. Topologia

Os Composes suportam produção (`prod`) e homologação (`homolog`) na mesma VPS, isoladas por (hoje o servidor Contabo hospeda só a homologação/dev; produção terá servidor próprio, ver ADR-004):

- projetos Docker Compose separados (`influeconnect-prod` e `influeconnect-homolog`);
- instâncias e volumes PostgreSQL 18 separados (`postgres_data` próprio por projeto, **sem porta exposta ao host**);
- redes internas separadas (`internal`) onde vivem `postgres` e `worker`;
- redes de borda separadas (`influeconnect-prod-edge` e `influeconnect-homolog-edge`), impedindo comunicação L2/L3 entre containers de homologação e produção;
- um único proxy reverso compartilhado (`influeconnect-proxy`, Caddy 2) publicando apenas as portas `80` e `443`, terminando TLS com o **Cloudflare Origin Certificate** (arquivos montados em modo somente leitura, nunca versionados).

```mermaid
flowchart TD
  User["Usuário (Browser / Mobile)"] -->|"HTTPS (TLS Edge)"| CF["Cloudflare (Proxy Laranja ON, Full Strict)"]
  CF -->|"HTTPS :443 (Origin Cert) / HTTP :80"| FW["VPS — UFW + DOCKER-USER (80/443 só IPs Cloudflare; 22 SSH)"]
  FW --> Proxy["influeconnect-proxy (Caddy 2)"]

  subgraph ProdEdge["Rede externa: influeconnect-prod-edge"]
    ProdWeb["prod-web (Next.js :3000)"]
    ProdApi["prod-api (.NET API :8080)"]
  end

  subgraph ProdInternal["Rede interna: influeconnect-prod_internal"]
    ProdWorker["prod-worker (.NET Worker :8081)"]
    ProdPg["prod-postgres (Postgres 18, volume persistente, sem porta host)"]
    ProdMig["prod-migrator (profile: migrate, sob demanda)"]
  end

  subgraph HomologEdge["Rede externa: influeconnect-homolog-edge"]
    HomWeb["homolog-web (Next.js :3000)"]
    HomApi["homolog-api (.NET API :8080)"]
  end

  subgraph HomologInternal["Rede interna: influeconnect-homolog_internal"]
    HomWorker["homolog-worker (.NET Worker :8081)"]
    HomPg["homolog-postgres (Postgres 18, volume persistente, sem porta host)"]
    HomMig["homolog-migrator (profile: migrate, sob demanda)"]
  end

  Proxy -->|"APP_DOMAIN, www.APP_DOMAIN"| ProdWeb
  Proxy -->|"api.APP_DOMAIN"| ProdApi
  Proxy -->|"homolog.APP_DOMAIN"| HomWeb
  Proxy -->|"api-homolog.APP_DOMAIN"| HomApi

  ProdWeb --> ProdApi
  ProdApi --> ProdPg
  ProdWorker --> ProdPg
  ProdMig -.->|"step explícito de deploy"| ProdPg

  HomWeb --> HomApi
  HomApi --> HomPg
  HomWorker --> HomPg
  HomMig -.->|"step explícito de deploy"| HomPg

  ProdPg -.->|"pg_dump + GPG (chave pública) -> S3"| R2["Cloudflare R2 (bucket backups)"]
  HomPg -.->|"pg_dump + GPG (chave pública) -> S3"| R2
```

### Mapeamento DNS (Cloudflare, proxy laranja ligado)

O domínio final ainda não está definido e é parametrizado pela variável `APP_DOMAIN`.

| Registro DNS | Tipo | Proxy Cloudflare | Destino no Proxy Reverso | Ambiente |
|---|---|---|---|---|
| `${APP_DOMAIN}` (`@`) | `A` / `AAAA` | Ligado (laranja) | `prod-web:3000` | Produção |
| `www.${APP_DOMAIN}` | `CNAME` → `@` (ou `A`) | Ligado (laranja) | `prod-web:3000` | Produção |
| `api.${APP_DOMAIN}` | `A` / `AAAA` | Ligado (laranja) | `prod-api:8080` | Produção |
| `homolog.${APP_DOMAIN}` | `A` / `AAAA` | Ligado (laranja) | `homolog-web:3000` | Homologação |
| `api-homolog.${APP_DOMAIN}` | `A` / `AAAA` | Ligado (laranja) | `homolog-api:8080` | Homologação |

> [!NOTE]
> **Decidido em 2026-12-06:** a API de homologação usa `api-homolog.${APP_DOMAIN}` (1º nível). O
> Universal SSL gratuito do Cloudflare cobre `${APP_DOMAIN}` e `*.${APP_DOMAIN}`, mas não um 2º nível.
> No certificado de origem, inclua `${APP_DOMAIN}` e `*.${APP_DOMAIN}`.

### Layout de diretórios na VPS

```text
/opt/influeconnect/
├── certs/
│   ├── origin.pem                     # Cloudflare Origin Certificate (chmod 644, nunca no Git)
│   └── origin.key                     # Chave privada do Origin Certificate (chmod 600, nunca no Git)
├── proxy/
│   ├── .env                           # APP_DOMAIN, PROXY_CERTS_DIR (chmod 600)
│   ├── docker-compose.proxy.yml       # Copiado de deploy/docker-compose.proxy.yml
│   └── proxy/
│       └── Caddyfile                  # Copiado de deploy/proxy/Caddyfile
├── homolog/
│   ├── .env                           # Variáveis de homologação (chmod 600)
│   ├── .deployed-sha                  # Último SHA implantado
│   └── docker-compose.deploy.yml      # Sincronizado automaticamente pelo workflow de deploy
├── prod/
│   ├── .env                           # Variáveis de produção (chmod 600)
│   ├── .deployed-sha                  # Último SHA implantado
│   └── docker-compose.deploy.yml      # Sincronizado automaticamente pelo workflow de deploy
├── backup/
│   ├── backup-public.asc              # SOMENTE a chave PÚBLICA GPG (chave privada NUNCA na VPS)
│   ├── homolog.env                    # Configuração de backup de homologação (chmod 600)
│   └── prod.env                       # Configuração de backup de produção (chmod 600)
└── scripts/
    └── backup/                        # Cópia de scripts/backup/*.sh
```

---

## 2. Decisões Técnicas e Justificativas

### 2.1 Proxy reverso: Caddy 2 (`caddy:2-alpine`)

**Escolha:** `caddy:2-alpine` ([deploy/docker-compose.proxy.yml](../../deploy/docker-compose.proxy.yml), [deploy/proxy/Caddyfile](../../deploy/proxy/Caddyfile)).

**Alternativas avaliadas:** Nginx (`nginx:alpine`) e Traefik.

**Por que Caddy 2:**

1. **Leve e simples:** imagem Alpine (~45 MB) e baixo consumo de RAM (~20–30 MB), com um único `Caddyfile` declarativo e legível.
2. **Interpolação nativa de variáveis:** suporta `{$APP_DOMAIN}` diretamente no `Caddyfile` sem depender de scripts `envsubst` na inicialização (como o Nginx exige).
3. **Resolução DNS dinâmica por requisição:** se um ambiente (`prod` ou `homolog`) estiver parado ou reiniciando, o proxy sobe normalmente e continua servindo o outro ambiente. O Nginx falha ao subir se um `proxy_pass` estático não resolver na inicialização (exigindo workarounds com `resolver 127.0.0.11` e variáveis).
4. **Suporte nativo a SignalR (WebSockets) e HTTP/2:** encaminha upgrades de WebSocket automaticamente sem configuração manual de headers `Upgrade`/`Connection`.
5. **Menor superfície de ataque que Traefik:** não requer montar `/var/run/docker.sock` (que equivaleria a privilégio de root no host em caso de comprometimento).
6. **Compatível com Cloudflare Origin Certificate:** com `auto_https disable_certs`, o Caddy não tenta emitir certificados ACME/Let's Encrypt, usa explicitamente `origin.pem`/`origin.key` em TLS 1.2/1.3 e mantém redirecionamento automático HTTP→HTTPS.

### 2.2 Migrações de banco como passo explícito de deploy (`migrator`)

A skill `.NET` proíbe `Database.Migrate()` no boot da API/Worker e recomenda `database update` ou `migrations script --idempotent` em etapa explícita de deploy (`.claude/skills/dotnet/references/persistence.md`).

Como a VPS **não** tem SDK .NET, código-fonte nem build local — e o Postgres não expõe porta para fora da rede Docker interna — adotamos uma imagem dedicada `ghcr.io/<owner>/influeconnect-migrator:<sha>` ([deploy/migrator/Dockerfile](../../deploy/migrator/Dockerfile)):

- **No CI (build time):** gera os 9 scripts SQL idempotentes (`dotnet tool run dotnet-ef migrations script --idempotent --no-build`) para todos os módulos (`Accounts`, `Creators`, `Verification`, `Discovery`, `Connections`, `Engagements`, `Billing`, `Reputation`, `Escrow`) e empacota apenas os `.sql` sobre `postgres:18-alpine` rodando com usuário não-root `postgres`.
- **No deploy (VPS):** o serviço `migrator` tem `profiles: ["migrate"]` (nunca sobe por acidente com `docker compose up -d`). O script [scripts/deploy/deploy-vps.sh](../../scripts/deploy/deploy-vps.sh) executa explicitamente `docker compose --profile migrate run --rm migrator` contra o `postgres` saudável antes de atualizar `api`, `worker` e `web`.
- **Paridade por SHA:** a imagem `migrator:<sha>` carrega exatamente as migrações daquele commit — inclusive na promoção manual de um SHA testado em homologação para produção.
- O script local [scripts/db/migrate-all.sh](../../scripts/db/migrate-all.sh) permanece inalterado para desenvolvimento local.

### 2.3 Esteira de deploy no GitHub Actions (desligada por padrão)

- **[.github/workflows/ci.yml](../../.github/workflows/ci.yml):**
  - Em `pull_request` e `push` na `main`: executa `backend`, `web` e `docker` (valida `docker-compose.yml`, `deploy/docker-compose.deploy.yml`, `deploy/docker-compose.proxy.yml` e compila as 4 imagens sem push).
  - Em `push` na `main` **somente quando `vars.DEPLOY_ENABLED == 'true'`**: executa `publish-images` (push no GHCR com tag `<github.sha>`) e `deploy-homolog` (`environment: homolog`).
- **[.github/workflows/deploy-production.yml](../../.github/workflows/deploy-production.yml):**
  - Disparo manual (`workflow_dispatch`) exigindo o `image_tag` (SHA completo de 40 caracteres hexadecimais já publicado no GHCR e validado em homologação).
  - Roda **somente** em `refs/heads/main` **e** quando `vars.DEPLOY_ENABLED == 'true'`.
  - Associado ao `environment: production`, onde deve ser configurada aprovação obrigatória (*Required reviewers*).
- **Segurança da esteira (conformidade SonarCloud):**
  - Todas as GitHub Actions fixadas por SHA completo de 40 caracteres com a tag em comentário (`# vX`).
  - `permissions: contents: read` no topo; `packages: write` concedido apenas no job `publish-images`.
  - Nenhum `${{ inputs.* }}` ou `${{ github.* }}` interpolado diretamente em `run:` (sempre passado via `env:` e validado por regex).
  - Deploy por OpenSSH nativo ([scripts/deploy/deploy-vps.sh](../../scripts/deploy/deploy-vps.sh)) com `StrictHostKeyChecking=yes` via `VPS_SSH_KNOWN_HOSTS`, sem actions de terceiros manipulando a chave SSH.

### Arquivos privados das vitrines

No Compose local, `minio-init` cria o bucket privado e aplica a regra que expira objetos em
`uploads/` após um dia. O MinIO usa `MINIO_API_CORS_ALLOW_ORIGIN` com a origem web do ambiente.
A API e o Worker usam `http://minio:9000` internamente. A assinatura usa `Storage__PublicEndpoint`
para cobrir o host que o navegador acessa.

No R2, mantenha o bucket privado e configure o CORS para a origem web exata do ambiente, com
`PUT` e `GET` e cabeçalho `Content-Type`. O navegador informa o comprimento do corpo automaticamente.
Configure uma regra de ciclo de vida de um dia somente para `uploads/`.
A validação do comprimento acontece também na aplicação. [CORS do R2](https://developers.cloudflare.com/r2/buckets/cors/)

### 2.4 Backup cifrado do PostgreSQL no Cloudflare R2

Conforme [ADR-002](../adr/adr-002.md) e premissas LGPD do baseline:

- **[scripts/backup/backup-postgres.sh](../../scripts/backup/backup-postgres.sh):**
  - Executa `pg_dump --format=custom --no-owner --no-acl --compress=6` via `docker exec` no container Postgres do ambiente (sem expor porta do banco).
  - Cifra o dump com **GnuPG assimétrico (`AES256`) usando exclusivamente a chave pública** (`BACKUP_PUBLIC_KEY_FILE`) em `GNUPGHOME` efêmero; o script **aborta imediatamente** se detectar qualquer chave privada no arquivo.
  - Remove o dump em texto claro antes do upload, gera sidecar `.sha256` e envia ambos para `s3://${R2_BUCKET_BACKUPS}/${DEPLOY_ENV}/postgres/`.
  - Usa `AWS_REQUEST_CHECKSUM_CALCULATION=when_required` e `AWS_RESPONSE_CHECKSUM_VALIDATION=when_required` para total compatibilidade do AWS CLI v2 com Cloudflare R2 e MinIO.
  - Aplica retenção configurável (`BACKUP_RETENTION_DAYS`, padrão `30` dias) apenas após upload bem-sucedido — e permite desligar a remoção pelo script (`BACKUP_PRUNE_ENABLED=false`) caso se opte por token R2 *write-only* + **Lifecycle Rule** no bucket R2 (proteção adicional contra ransomware apagar backups históricos).
- **[scripts/backup/restore-postgres.sh](../../scripts/backup/restore-postgres.sh):**
  - Baixa o objeto indicado (ou `latest`), valida `.sha256`, decifra usando `BACKUP_PRIVATE_KEY_FILE` (fornecida somente durante a sessão de recuperação em diretório temporário limpo no `EXIT`), valida integridade com `pg_restore --list`, bloqueia sobrescrita de banco não vazio sem `RESTORE_CONFIRM=YES` e restaura com `pg_restore --clean --if-exists --no-owner --no-acl --exit-on-error`.
- **Agendamento:** unidades parametrizadas `systemd` ([deploy/backup/influeconnect-backup@.service](../../deploy/backup/influeconnect-backup@.service) e [deploy/backup/influeconnect-backup@.timer](../../deploy/backup/influeconnect-backup@.timer)), rodando diariamente às `03:15 UTC` (`00:15 BRT`) com jitter de 15 min e logs no `journald`. Alternativa em `cron` documentada na seção 6.

---

## 3. Variáveis, Segredos e Certificados por Ambiente

> **Regra:** nenhum segredo real entra no repositório. Todos os arquivos `.env*`, `*.pem`, `*.key`, `*.asc` e `*.gpg` estão no `.gitignore`.

### 3.1 GitHub Actions — Variáveis e Secrets

| Escopo GitHub | Tipo | Nome | Descrição / Observação |
|---|---|---|---|
| Repository | **Variable** | `DEPLOY_ENABLED` | Chave liga/desliga do deploy. Manter ausente ou `false` até a VPS existir; definir `true` somente na ativação final. |
| Environment `homolog` e `production` | **Secret** | `VPS_HOST` | IP público ou hostname da VPS do ambiente. |
| Environment `homolog` e `production` | **Secret** | `VPS_PORT` | Porta SSH da VPS (padrão `22`). |
| Environment `homolog` e `production` | **Secret** | `VPS_USER` | Usuário não-root de deploy na VPS (ex.: `deploy`). |
| Environment `homolog` e `production` | **Secret** | `VPS_SSH_PRIVATE_KEY` | Chave privada SSH ED25519 dedicada ao GitHub Actions (sem passphrase). |
| Environment `homolog` e `production` | **Secret** | `VPS_SSH_KNOWN_HOSTS` | Saída verificada de `ssh-keyscan -p <porta> <VPS_HOST>` para `StrictHostKeyChecking=yes`. |
| Environment `homolog` e `production` | **Secret** | `GHCR_PULL_USERNAME` | Usuário GitHub (ou bot) usado pela VPS para `docker login ghcr.io`. |
| Environment `homolog` e `production` | **Secret** | `GHCR_PULL_TOKEN` | Fine-grained PAT ou Classic PAT com escopo mínimo `read:packages` para pull de imagens privadas do GHCR. |

**Proteção dos GitHub Environments:**

- `homolog`: deployment branch policy restrita a `main`; deploy automático a cada merge.
- `production`: deployment branch policy restrita a `main` + **Required reviewers** (mínimo 1 sócio/mantenedor aprovando antes de iniciar o job).

### 3.2 VPS — Proxy Reverso (`/opt/influeconnect/proxy/.env`)

Template: [deploy/.env.proxy.example](../../deploy/.env.proxy.example)

| Variável | Obrigatória | Exemplo de formato | Descrição |
|---|---|---|---|
| `APP_DOMAIN` | Sim | `influeconnect.com.br` | Domínio raiz sem `https://` nem barra final. |
| `PROXY_CERTS_DIR` | Não (padrão `/opt/influeconnect/certs`) | `/opt/influeconnect/certs` | Diretório na VPS contendo `origin.pem` e `origin.key`. |

### 3.3 VPS — Certificados TLS (`/opt/influeconnect/certs/`)

| Arquivo | Permissão | Origem |
|---|---|---|
| `/opt/influeconnect/certs/origin.pem` | `0644` (`root:deploy`) | Certificado de Origem gerado no painel Cloudflare (SSL/TLS → Origin Server) cobrindo `${APP_DOMAIN}`, `*.${APP_DOMAIN}` e `*.homolog.${APP_DOMAIN}`. |
| `/opt/influeconnect/certs/origin.key` | `0600` (`root:root` ou legível pelo container Caddy, conforme UID) | Chave privada gerada junto ao Origin Certificate no Cloudflare. **Nunca versionar.** |

### 3.4 VPS — Ambientes da Aplicação (`/opt/influeconnect/homolog/.env` e `/opt/influeconnect/prod/.env`)

Template: [deploy/.env.deploy.example](../../deploy/.env.deploy.example) (`chmod 600`, dono `deploy:deploy`).

| Variável | Obrigatória | Homologação | Produção | Consumidor |
|---|---|---|---|---|
| `DEPLOY_ENV` | Sim | `homolog` | `prod` | Compose (nome do projeto, containers, rede `edge`, aliases) |
| `GHCR_OWNER` | Sim | `<owner-minusculo>` | `<owner-minusculo>` | Compose (prefixo `ghcr.io/<owner>/...`) |
| `IMAGE_TAG` | Sim | Atualizado no deploy (SHA 40 chars) | Atualizado no deploy (SHA 40 chars) | Compose (`api`, `worker`, `web`, `migrator`) |
| `APP_DOMAIN` | Sim | `<dominio>` | `<dominio>` | Referência do ambiente |
| `ASPNETCORE_ENVIRONMENT` | Sim | `Staging` | `Production` | `api`, `worker` |
| `POSTGRES_DB` | Sim | `influeconnect_homolog` | `influeconnect_prod` | `postgres`, `migrator`, `api`, `worker` |
| `POSTGRES_USER` | Sim | `influeconnect_homolog` | `influeconnect_prod` | `postgres`, `migrator`, `api`, `worker` |
| `POSTGRES_PASSWORD` | Sim | Senha forte exclusiva (32+ chars) | Senha forte exclusiva (32+ chars) | `postgres`, `migrator`, `api`, `worker` |
| `Storage__Endpoint` | Sim | Origem da API S3 do R2 | Origem da API S3 do R2 | `api`, `worker` |
| `Storage__PublicEndpoint` | Sim | Mesma origem S3, usada para assinar URLs do navegador | Mesma origem S3, usada para assinar URLs do navegador | `api`, `worker` |
| `Storage__AccessKey` | Sim | Chave exclusiva do bucket de arquivos de homolog | Chave exclusiva do bucket de arquivos de prod | `api`, `worker` |
| `Storage__SecretKey` | Sim | Segredo da chave de homolog | Segredo da chave de prod | `api`, `worker` |
| `Storage__Bucket` | Sim | `influeconnect-files-homolog` | `influeconnect-files-prod` | `api`, `worker` |
| `Storage__Region` | Sim | `auto` | `auto` | `api`, `worker` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Opcional | Endpoint OTLP (ou vazio) | Endpoint OTLP (ou vazio) | `api`, `worker`, `web` |
| `SENTRY_DSN` | Recomendada | DSN Sentry projeto backend (homolog) | DSN Sentry projeto backend (prod) | `api`, `worker` (`Sentry__Dsn`) |
| `NEXT_PUBLIC_SENTRY_DSN` | Recomendada | DSN Sentry projeto web (homolog) | DSN Sentry projeto web (prod) | `web` (ver Pendência §7.2) |
| `RESEND_API_KEY` | Quando CAP-001+ | Chave Resend (teste/homolog) | Chave Resend (prod) | `api`, `worker` (`Email__ResendApiKey`) |
| `RESEND_FROM_EMAIL` | Quando CAP-001+ | `nao-responder@homolog.<dominio>` | `nao-responder@<dominio>` | `api`, `worker` (`Email__FromEmail`) |
| `STRIPE_SECRET_KEY` | Quando Billing | `sk_test_...` | `sk_live_...` | `api`, `worker` (`Stripe__SecretKey`) |
| `STRIPE_WEBHOOK_SECRET` | Quando Billing | `whsec_...` (teste) | `whsec_...` (prod) | `api`, `worker` (`Stripe__WebhookSecret`) |
| `NEXT_PUBLIC_STRIPE_PUBLISHABLE_KEY` | Quando Billing | `pk_test_...` | `pk_live_...` | `web` (ver Pendência §7.2) |
| `GOOGLE_CLIENT_ID` | Quando CAP-001+ | Client ID OAuth (homolog) | Client ID OAuth (prod) | `api` (`Authentication__Google__ClientId`) |
| `GOOGLE_CLIENT_SECRET` | Quando CAP-001+ | Client Secret OAuth (homolog) | Client Secret OAuth (prod) | `api` (`Authentication__Google__ClientSecret`) |
| `API_BASE_URL` | Sim | `http://api:8080` | `http://api:8080` | `web` (chamadas SSR pela rede interna) |
| `NEXT_PUBLIC_API_BASE_URL` | Opcional | `https://api-homolog.<dominio>` | `https://api.<dominio>` | `web` (ver Pendência §7.2) |

### 3.5 VPS — Backup (`/opt/influeconnect/backup/homolog.env` e `/opt/influeconnect/backup/prod.env`)

Template: [deploy/.env.backup.example](../../deploy/.env.backup.example) (`chmod 600`, dono `deploy:deploy`).

| Variável | Obrigatória | Homologação | Produção |
|---|---|---|---|
| `DEPLOY_ENV` | Sim | `homolog` | `prod` |
| `POSTGRES_CONTAINER` | Sim | `influeconnect-homolog-postgres` | `influeconnect-prod-postgres` |
| `POSTGRES_DB` | Sim | `influeconnect_homolog` | `influeconnect_prod` |
| `POSTGRES_USER` | Sim | `influeconnect_homolog` | `influeconnect_prod` |
| `POSTGRES_PASSWORD` | Sim | Mesma senha de `/opt/influeconnect/homolog/.env` | Mesma senha de `/opt/influeconnect/prod/.env` |
| `R2_ENDPOINT` | Sim | `https://<account>.r2.cloudflarestorage.com` | `https://<account>.r2.cloudflarestorage.com` |
| `R2_REGION` | Não (`auto`) | `auto` | `auto` |
| `R2_ACCESS_KEY_ID` | Sim | Token R2 dedicado **apenas** ao bucket de backups | Token R2 dedicado **apenas** ao bucket de backups |
| `R2_SECRET_ACCESS_KEY` | Sim | Segredo do token R2 de backups | Segredo do token R2 de backups |
| `R2_BUCKET_BACKUPS` | Sim | `influeconnect-backups` | `influeconnect-backups` |
| `BACKUP_PUBLIC_KEY_FILE` | Sim | `/opt/influeconnect/backup/backup-public.asc` | `/opt/influeconnect/backup/backup-public.asc` |
| `BACKUP_RETENTION_DAYS` | Não (`30`) | `7` | `30` |
| `BACKUP_PRUNE_ENABLED` | Não (`true`) | `true` (ou `false` com R2 Lifecycle + token write-only) | `true` (ou `false` com R2 Lifecycle + token write-only) |

---

## 4. Checklist de Endurecimento da VPS (Hardening)

Execute todos os itens abaixo **antes** de subir qualquer container ou expor a VPS à internet:

- [ ] **Sistema operacional atualizado:** Ubuntu 24.04 LTS (ou Debian 12+) (dev: Contabo; produção: provedor a definir, preferencialmente com região Brasil); rodar `apt update && apt upgrade -y`.
- [ ] **Usuário não-root dedicado (`deploy`):**
  ```bash
  adduser --disabled-password --gecos "" deploy
  usermod -aG sudo,docker deploy
  mkdir -p /home/deploy/.ssh && chmod 700 /home/deploy/.ssh
  # Copie as chaves públicas SSH autorizadas (admin + chave dedicada do GitHub Actions)
  # para /home/deploy/.ssh/authorized_keys com chmod 600 e chown deploy:deploy
  ```
  > Nota: o grupo `docker` equivale a privilégio administrativo sobre containers; restrinja o acesso à conta `deploy` apenas às chaves autorizadas.
- [ ] **SSH endurecido (`/etc/ssh/sshd_config.d/01-influeconnect-hardening.conf`):** o prefixo `01` é obrigatório: o sshd usa o primeiro valor lido e o `50-cloud-init.conf` pode religar a senha. Também grave `ssh_pwauth: false` em `/etc/cloud/cloud.cfg.d/99-influeconnect-ssh.cfg`. Antes de `PermitRootLogin no`, dê sudo sem senha ao `deploy` (`/etc/sudoers.d/90-influeconnect-deploy`, validado com `visudo -cf`).
  ```text
  PermitRootLogin no
  PasswordAuthentication no
  KbdInteractiveAuthentication no
  PubkeyAuthentication yes
  AuthenticationMethods publickey
  MaxAuthTries 3
  LoginGraceTime 30
  X11Forwarding no
  AllowUsers deploy
  ```
  Teste uma **nova** sessão SSH como `deploy` antes de encerrar a sessão `root`, e valide com `sshd -t && systemctl reload ssh`.
- [ ] **Firewall (UFW) — somente 22, 80 e 443 (80/443 restritos aos IPs do Cloudflare):**
  ```bash
  ufw default deny incoming
  ufw default allow outgoing

  # SSH (idealmente restrito a IP fixo/VPN dos operadores + runners, ou ao menos com rate-limit)
  ufw limit 22/tcp comment 'SSH rate-limited'

  # Permitir 80 e 443 SOMENTE dos ranges oficiais do Cloudflare (https://www.cloudflare.com/ips/)
  for ip in $(curl -fsS https://www.cloudflare.com/ips-v4); do
    ufw allow proto tcp from "$ip" to any port 80,443 comment 'Cloudflare IPv4'
  done
  for ip in $(curl -fsS https://www.cloudflare.com/ips-v6); do
    ufw allow proto tcp from "$ip" to any port 80,443 comment 'Cloudflare IPv6'
  done

  ufw enable
  ufw status verbose
  ```
- [ ] **Atenção crítica — Docker contornando o UFW (`DOCKER-USER` chain):**
  Por padrão, portas publicadas por containers Docker (`ports: ["80:80", "443:443"]`) entram pela chain `FORWARD` / `DOCKER` do `iptables` e **ignoram regras `INPUT` do UFW**! Para garantir que `80` e `443` no container Caddy aceitem tráfego **somente** dos IPs do Cloudflare (bloqueando acesso direto ao IP da VPS), aplique uma das duas mitigações obrigatórias:
  1. Configurar regras na chain `DOCKER-USER` (via `ufw-docker` ou script persistido em `/etc/ufw/after.rules` permitindo `ESTABLISHED,RELATED`, subnets internas do Docker e os ranges IPv4/IPv6 do Cloudflare para portas `80,443`, com `DROP` ao final para tráfego vindo da interface pública `eth0`/`ens3`); **e/ou**
  2. Habilitar **Cloudflare Authenticated Origin Pulls (mTLS)** no Caddy (verificando o certificado cliente do Cloudflare na camada TLS), garantindo que mesmo qualquer pacote que chegue à porta 443 fora do Cloudflare seja rejeitado no handshake TLS.
  > Agende revisão periódica da lista de IPs do Cloudflare (`https://www.cloudflare.com/ips-v4` e `ips-v6`) ou use `ufw-docker` + Authenticated Origin Pulls em conjunto.
- [ ] **Atualizações automáticas de segurança (`unattended-upgrades`):**
  ```bash
  apt install -y unattended-upgrades apt-listchanges
  dpkg-reconfigure -plow unattended-upgrades
  # Verificar /etc/apt/apt.conf.d/50unattended-upgrades:
  # - Unattended-Upgrade::Automatic-Reboot "false"; (ou janela controlada fora de pico)
  # - Unattended-Upgrade::Remove-Unused-Dependencies "true";
  ```
- [ ] **`fail2ban` para SSH:**
  ```bash
  apt install -y fail2ban
  cat <<'EOF' > /etc/fail2ban/jail.d/sshd.local
  [sshd]
  enabled = true
  backend = systemd
  port = ssh
  maxretry = 5
  findtime = 10m
  bantime = 1h
  EOF
  systemctl enable --now fail2ban
  fail2ban-client status sshd
  ```
- [ ] **Hardening e limites do Docker Engine (`/etc/docker/daemon.json`):**
  ```json
  {
    "log-driver": "json-file",
    "log-opts": {
      "max-size": "10m",
      "max-file": "3"
    },
    "live-restore": true,
    "no-new-privileges": true
  }
  ```
  Reinicie com `systemctl restart docker` após criar o arquivo.
- [ ] **Sincronização de relógio (NTP) e monitoramento básico:** confirmar `timedatectl status` (`System clock synchronized: yes`) e configurar alerta de uso de disco (> 80%) e falha no timer `influeconnect-backup@prod.timer`.

---

## 5. Passo a Passo de Ativação (Quando a VPS Existir)

Siga esta ordem exata para ativar a plataforma com segurança:

### Fase 1 — Provisionar e endurecer a VPS

1. Contrate a VPS do ambiente (dev: Contabo, já contratada; produção: provedor a definir, preferencialmente região Brasil; mínimo recomendado por ambiente: 2 vCPU, 4 GB RAM, 40+ GB SSD).
2. Execute integralmente o **Checklist de Endurecimento (§4)**.
3. Instale Docker Engine + Docker Compose plugin oficial (`docker compose version`) e GnuPG (`gpg --version`).

### Fase 2 — Configurar Cloudflare (DNS, TLS e R2)

1. Aponte os registros DNS da tabela da **§1** para o IP da VPS com **proxy laranja ligado**.
2. Em **SSL/TLS → Overview**, selecione o modo **Full (Strict)**.
3. Em **SSL/TLS → Origin Server**, gere um **Origin Certificate** (RSA 2048 ou ECDSA, validade 15 anos) incluindo os hostnames:
   - `${APP_DOMAIN}`
   - `*.${APP_DOMAIN}`
   - `*.homolog.${APP_DOMAIN}`
4. Use `api-homolog.${APP_DOMAIN}` para a API de homologação (decidido; ver **§1**).
5. Em **R2 Object Storage**:
   - Crie buckets separados (conforme baseline AB7):
     - `influeconnect-files-homolog` e `influeconnect-files-prod` (arquivos da aplicação, privados);
     - `influeconnect-backups` (exclusivo para backups).
   - Configure **Lifecycle Rules** em `influeconnect-backups`:
     - Abortar multipart uploads incompletos após `1 dia`;
     - (Opcional recomendado) Expirar objetos sob `homolog/postgres/` após `7 dias` e `prod/postgres/` após `30 dias` (permite usar token R2 *write-only* com `BACKUP_PRUNE_ENABLED=false`).
   - Gere API Tokens R2 **segregados**: um para arquivos de homolog, um para arquivos de prod e um dedicado apenas ao bucket `influeconnect-backups`.

### Fase 3 — Gerar par de chaves GPG de backup (OFFLINE!) e preparar `/opt/influeconnect`

1. **Na estação segura de um sócio (NUNCA na VPS e NUNCA no repositório):**
   ```bash
   gpg --full-generate-key   # RSA 4096 ou ECC (Curve 25519), com passphrase forte
   gpg --armor --export "InflueConnect Backup" > backup-public.asc
   gpg --armor --export-secret-keys "InflueConnect Backup" > backup-private.asc
   ```
   - Guarde `backup-private.asc` e a passphrase em cofre seguro (ex.: 1Password/Bitwarden dos sócios, em entradas separadas). **Apague `backup-private.asc` do disco local após guardar no cofre.**
   - Copie **somente** `backup-public.asc` para `/opt/influeconnect/backup/backup-public.asc` na VPS.
2. Na VPS (como usuário `deploy`), crie diretórios e redes externas de borda:
   ```bash
   sudo mkdir -p /opt/influeconnect/{certs,proxy/proxy,homolog,prod,backup,scripts/backup}
   sudo chown -R deploy:deploy /opt/influeconnect

   docker network create influeconnect-prod-edge
   docker network create influeconnect-homolog-edge
   ```
3. Instale o Origin Certificate em `/opt/influeconnect/certs/origin.pem` (`chmod 644`) e `/opt/influeconnect/certs/origin.key` (`chmod 600`).
4. Copie da branch `main` para a VPS:
   - `deploy/docker-compose.proxy.yml` → `/opt/influeconnect/proxy/docker-compose.proxy.yml`
   - `deploy/proxy/Caddyfile` → `/opt/influeconnect/proxy/proxy/Caddyfile`
   - `scripts/backup/*.sh` → `/opt/influeconnect/scripts/backup/` (`chmod +x`)
5. Crie e preencha os arquivos `.env` (`chmod 600`) a partir dos templates em `deploy/`:
   - `/opt/influeconnect/proxy/.env`
   - `/opt/influeconnect/homolog/.env`
   - `/opt/influeconnect/prod/.env`
   - `/opt/influeconnect/backup/homolog.env`
   - `/opt/influeconnect/backup/prod.env`
6. Suba o proxy reverso compartilhado e valide:
   ```bash
   cd /opt/influeconnect/proxy
   docker compose --env-file .env -f docker-compose.proxy.yml up -d
   docker compose --env-file .env -f docker-compose.proxy.yml ps
   ```

### Fase 4 — Configurar GitHub Environments, Secrets e ligar a esteira

1. Em **Settings → Environments**, crie `homolog` e `production`:
   - `homolog`: branch `main` apenas.
   - `production`: branch `main` apenas + **Required reviewers** habilitado.
2. Preencha os secrets listados na **§3.1** nos dois environments (`VPS_HOST`, `VPS_PORT`, `VPS_USER`, `VPS_SSH_PRIVATE_KEY`, `VPS_SSH_KNOWN_HOSTS`, `GHCR_PULL_USERNAME`, `GHCR_PULL_TOKEN`).
3. Em **Settings → Secrets and variables → Actions → Variables**, crie `DEPLOY_ENABLED` = `true`.

### Fase 5 — Primeiro deploy, ativação do backup e validação (condição ADR-002)

1. Faça um merge na `main` (ou re-execute o workflow `CI` na `main`) e acompanhe `publish-images` → `deploy-homolog`.
2. Valide homologação externamente via Cloudflare:
   - `https://homolog.${APP_DOMAIN}/api/health/live` e `/api/health/ready`
   - `https://api-homolog.${APP_DOMAIN}/health/live` e `/health/ready`
3. Instale e ative os timers de backup na VPS (ver **§6.1**).
4. **Condição obrigatória da ADR-002 antes de produção:** execute um ciclo real de backup de `homolog` para o R2 (`sudo systemctl start influeconnect-backup@homolog.service`) e um teste real de **restauração** em um container Postgres descartável usando a chave privada do cofre, comprovando a leitura dos 9 schemas.
5. Dispare o workflow **Deploy Production** (`workflow_dispatch`) informando o SHA completo validado em homologação, aprove o gate no environment `production` e valide os endpoints de produção.
6. Somente após concluir todos os passos acima, atualize `docs/product/flow-state.json` (`foundation.platform_ready = true`, `foundation.status = "done"`).

---

## 6. Operação: Backups, Restauração e Rollback

### 6.1 Agendamento de backups (`systemd timer` — recomendado)

Na VPS (como `root`):

```bash
cp deploy/backup/influeconnect-backup@.service /etc/systemd/system/
cp deploy/backup/influeconnect-backup@.timer /etc/systemd/system/
systemctl daemon-reload

systemctl enable --now influeconnect-backup@prod.timer
systemctl enable --now influeconnect-backup@homolog.timer

# Verificar próximos agendamentos e logs
systemctl list-timers 'influeconnect-backup@*'
journalctl -u influeconnect-backup@prod.service -n 50 --no-pager
```

**Alternativa com `cron`** (caso prefira não usar `systemd timer`, no `crontab -e` do usuário `deploy`):

```cron
SHELL=/bin/bash
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin

# Backup diário cifrado: homolog às 03:00 UTC e prod às 03:15 UTC
0 3 * * * set -a; source /opt/influeconnect/backup/homolog.env; set +a; /opt/influeconnect/scripts/backup/backup-postgres.sh >> /var/log/influeconnect-backup-homolog.log 2>&1
15 3 * * * set -a; source /opt/influeconnect/backup/prod.env; set +a; /opt/influeconnect/scripts/backup/backup-postgres.sh >> /var/log/influeconnect-backup-prod.log 2>&1
```

### 6.2 Procedimento de restauração (desastre ou drill trimestral)

1. Obtenha a chave privada GPG (`backup-private.asc`) do cofre em um diretório temporário (`chmod 700`) — **nunca** a salve permanentemente na VPS.
2. Em **drill** (recomendado trimestralmente), suba um container `postgres:18` descartável e restaure nele sem tocar no banco ativo.
3. Em **recuperação de desastre** no ambiente alvo:
   - Pare `api` e `worker` do ambiente para evitar escritas concorrentes:
     ```bash
     cd /opt/influeconnect/prod
     docker compose --env-file .env -f docker-compose.deploy.yml stop api worker
     ```
   - Execute a restauração (substituindo `BACKUP_OBJECT_KEY=latest` pelo caminho exato se quiser um ponto anterior):
     ```bash
     set -a
     source /opt/influeconnect/backup/prod.env
     set +a
     BACKUP_PRIVATE_KEY_FILE=/tmp/recovery/backup-private.asc \
     BACKUP_PRIVATE_KEY_PASSPHRASE_FILE=/tmp/recovery/passphrase.txt \
     BACKUP_OBJECT_KEY=latest \
     RESTORE_CONFIRM=YES \
       /opt/influeconnect/scripts/backup/restore-postgres.sh
     ```
   - Apague imediatamente `/tmp/recovery` (`shred -u` / `rm -rf`).
   - Suba novamente `api` e `worker` e verifique `/health/ready`.

### 6.3 Teste local do ciclo backup → restauração

Qualquer desenvolvedor com Docker e GnuPG instalados pode validar o ciclo completo localmente (Postgres 18 descartável + MinIO simulando R2 + chave GPG efêmera + retenção + verificação de cifra + paridade de dados):

```bash
bash scripts/backup/test-backup-restore.sh
```

### 6.4 Rollback de release

1. Identifique o SHA estável anterior (histórico de execuções do workflow `Deploy Production` ou `/opt/influeconnect/prod/.deployed-sha` antes da troca).
2. Execute o workflow **Deploy Production** informando o SHA anterior.
3. **Atenção às migrações:** conforme o baseline arquitetural (*Versionamento*), migrações são sempre compatíveis com a versão anterior do código (*expand-and-contract*). Caso um incidente exija reverter o schema, use restauração de backup (§6.2) ou uma nova migration corretiva (migrations já aplicadas são imutáveis).

---

## 7. Pendências de Aplicação e Pré-Produção

> Registradas aqui sem alterar código de aplicação nesta branch (`chore/plataforma`). Devem ser endereçadas nas capacidades de negócio ou antes da abertura para usuários reais:

1. **`UseForwardedHeaders()` na API (`src/InflueConnect.Api/Extensions/PipelineExtensions.cs`):**
   A API ainda não configura `ForwardedHeadersOptions` (`X-Forwarded-For`, `X-Forwarded-Proto`, `X-Forwarded-Host`) confiando na rede do proxy Caddy. Sem isso, atrás do Cloudflare + Caddy, a API enxergará requisições como `http://` e IP do container do proxy — impactando redirect URIs do Google OAuth, cookies `Secure` e rate limiting por IP real (CAP-001).
2. **Variáveis `NEXT_PUBLIC_*` em build-time vs promoção de imagem única (`web/Dockerfile`):**
   Atualmente `web/Dockerfile` executa `npm run build` sem `ARG` e o Next.js embute variáveis `NEXT_PUBLIC_*` em tempo de build. Para promover a **mesma imagem imutável (`<sha>`)** de `homolog` para `prod` com valores distintos de `NEXT_PUBLIC_SENTRY_DSN`, `NEXT_PUBLIC_STRIPE_PUBLISHABLE_KEY` e `NEXT_PUBLIC_API_BASE_URL`, a aplicação web deverá:
   - manter chamadas à API pelo servidor do Next.js usando `API_BASE_URL` (em runtime, conforme o baseline); e
   - injetar configurações públicas de cliente (Sentry/Stripe) em runtime (ex.: via Server Component dinâmico lendo `process.env` no servidor e passando ao client provider) em vez de depender de `NEXT_PUBLIC_*` estáticas de build.
3. **CORS e `AllowedHosts` restrito na API (`src/InflueConnect.Api/appsettings.json`):**
   Atualmente `AllowedHosts` está como `"*"` e não há política de CORS configurada. Quando SignalR ou chamadas diretas do browser para `api.${APP_DOMAIN}` entrarem, configurar `AllowedHosts` e `Cors:AllowedOrigins` por variável de ambiente.
4. **Readiness probe real na Web (`web/src/app/api/health/ready/route.ts`):**
   Atualmente retorna `{ "status": "Healthy" }` estático. Quando a web consumir a API, evoluir `/api/health/ready` para verificar conectividade leve com `API_BASE_URL/health/live` (ou manter separado conforme necessidade de degradação).
5. **Variáveis da CAP-001 alinhadas (2026-12-06):** `deploy/docker-compose.deploy.yml` passa `App__WebBaseUrl`, `Auth__Jwt__*` e `Google__ClientIds` à `api`; `App__WebBaseUrl`, `Email__Mode` (padrão `resend`), `Email__From` e `RESEND_API_KEY` ao `worker`; `SESSION_SECRET` e `NEXT_PUBLIC_GOOGLE_CLIENT_ID` à `web`. As obrigatórias usam `${VAR:?}` e o compose falha explicitamente se faltarem. O Caddy preserva o `Referrer-Policy: no-referrer` da aplicação (`?Referrer-Policy`) e remove `token`, `email`, `Referer`, `Cookie` e `Authorization` dos logs. `Storage__*` e `Stripe__*` seguem mapeadas para capacidades futuras.
6. **Subdomínio da API de homologação:** decidido `api-homolog.${APP_DOMAIN}` (2026-12-06), já refletido no `Caddyfile`.
7. **Validação jurídica (OD8 / AB4) e estado da fundação:**
   Política de retenção LGPD (AB4) e validação jurídica (OD8) bloqueiam o lançamento em produção. `docs/product/flow-state.json` permanece com `foundation.platform_ready = false` até a VPS e os backups reais no R2 estarem ativos e verificados.

## 6.1 Servidor de desenvolvimento (Contabo) — estado em 2026-12-06

Configurado por chave SSH, sem uso de senha, e verificado depois de um reboot:

| Item | Estado |
|---|---|
| Sistema | Ubuntu 24.04.5, kernel 6.8.0-155, fuso America/Sao_Paulo, `unattended-upgrades` só para segurança, sem reboot automático |
| Acesso | Usuário `deploy` (grupos `sudo` e `docker`, sudo sem senha em `/etc/sudoers.d/90-influeconnect-deploy`), chaves admin e GitHub (esta com `no-pty`, sem forwarding) |
| SSH | `01-influeconnect-hardening.conf`: só chave, `PermitRootLogin no`, `AllowUsers deploy`, `MaxAuthTries 3`; senha do cloud-init neutralizada |
| Firewall | UFW deny incoming, `limit 22/tcp`, 80/443 só das faixas do Cloudflare; DOCKER-USER em `/etc/ufw/after*.rules`; atualizar faixas com `/usr/local/sbin/influeconnect-firewall-cloudflare.sh` |
| fail2ban | jail `sshd` (5 falhas em 10 min, ban de 1 h) |
| Docker | Engine + Compose pelo repositório oficial, log rotation, `live-restore`, `no-new-privileges`; redes `-prod-edge` e `-homolog-edge` |
| Arquivos | `/opt/influeconnect` (dono `deploy`); `.env` de cada ambiente com permissão 600 e segredos próprios gerados por ambiente |
| Backup | unidades `influeconnect-backup@.service/.timer` instaladas e **desabilitadas** até a chave GPG pública existir |

**Reversão:** SSH com `/root/ssh-rollback.sh` (via `sudo` como `deploy`) ou console VNC da Contabo;
firewall com `ufw disable` e restauração de `/etc/ufw/after*.rules.influeconnect.orig`.
