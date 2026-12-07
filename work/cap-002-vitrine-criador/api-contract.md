# API Contract — CAP-002 Vitrine do criador

> **Gerado a partir de:** `work/cap-002-vitrine-criador/prd.md` (v1.0) e `api-contract.yaml`
> **Data:** 2026-12-07
> **Status:** Aprovado
> **Versão do contrato:** 1.0.1

Este documento deriva do YAML, que é a fonte de verdade dos schemas e dos exemplos.

## Operações (16)

Toda operação autenticada também pode responder `401`, e todas podem responder `500`.

| Método | Path | Operação | O que faz | Respostas |
|---|---|---|---|---|
| `POST` | `/showcases/me` | `startShowcase` | Começar a vitrine | 201 · 403 · 409 |
| `GET` | `/showcases/me` | `getMyShowcase` | Obter a própria vitrine | 200 · 403 · 404 |
| `PUT` | `/showcases/me/profile` | `saveShowcaseProfile` | Salvar nome público e bio | 200 · 400 · 403 · 404 · 422 |
| `POST` | `/showcases/me/photo-uploads` | `createPhotoUpload` | Autorizar o envio da foto | 201 · 400 · 403 · 404 · 422 · 429 |
| `PUT` | `/showcases/me/photo` | `applyShowcasePhoto` | Aplicar a foto enviada | 200 · 400 · 403 · 404 · 422 · 429 |
| `PUT` | `/showcases/me/networks` | `saveShowcaseNetworks` | Salvar as redes | 200 · 400 · 403 · 404 · 409 · 422 |
| `PUT` | `/showcases/me/positioning` | `saveShowcasePositioning` | Salvar cidade-base e nichos | 200 · 400 · 403 · 404 · 422 |
| `POST` | `/showcases/me/packages` | `createPackage` | Criar pacote | 201 · 400 · 403 · 404 · 422 |
| `PUT` | `/showcases/me/packages/{packageId}` | `updatePackage` | Editar pacote | 200 · 400 · 403 · 404 · 422 |
| `DELETE` | `/showcases/me/packages/{packageId}` | `deletePackage` | Excluir pacote | 204 · 403 · 404 · 422 |
| `POST` | `/showcases/me/packages/{packageId}/pause` | `pausePackage` | Pausar pacote | 200 · 403 · 404 · 422 |
| `POST` | `/showcases/me/packages/{packageId}/reactivate` | `reactivatePackage` | Reativar pacote | 200 · 403 · 404 |
| `PUT` | `/showcases/me/media-kit` | `saveShowcaseMediaKit` | Salvar o mídia kit | 200 · 400 · 403 · 404 · 422 |
| `POST` | `/showcases/me/publish` | `publishShowcase` | Publicar ou republicar | 200 · 403 · 404 · 422 |
| `POST` | `/showcases/me/pause` | `pauseShowcase` | Pausar a vitrine | 200 · 403 · 404 · 422 |
| `GET` | `/creator-niches` | `listCreatorNiches` | Listar nichos | 200 |

As cidades vêm de `GET /regions/states` e `GET /regions/states/{stateCode}/municipalities`, do contrato
da CAP-001, sem alteração.

## Envio da foto

1. O cliente chama `createPhotoUpload` com o tipo e o tamanho do arquivo e recebe a URL assinada.
2. Envia o arquivo com `PUT` direto para o armazenamento, com os cabeçalhos devolvidos.
3. Chama `applyShowcasePhoto` com o `uploadId` e o recorte. A API confere o arquivo real, recorta, remove
   os metadados, troca a foto e apaga a anterior.

Um envio que não chega ao passo 3 expira e não altera a vitrine.

## Códigos de erro

O cliente trata o `code`, nunca o texto.

| `code` | Status | Significado | Onde |
|---|---|---|---|
| `CREATORS_VALIDATION_ERROR` | 400 | Requisição inválida | `applyShowcasePhoto`, `createPackage`, `createPhotoUpload`, `saveShowcaseMediaKit`, `saveShowcaseNetworks`, `saveShowcasePositioning`, `saveShowcaseProfile`, `updatePackage` |
| `CREATORS_UNAUTHENTICATED` | 401 | Autenticação necessária | todas as autenticadas |
| `ACCOUNTS_ACCOUNT_SUSPENDED` | 403 | Conta suspensa | todas as autenticadas |
| `ACCOUNTS_EMAIL_NOT_CONFIRMED` | 403 | Confirme seu e-mail para publicar | `publishShowcase` |
| `ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED` | 403 | Aceite os termos atuais | todas as autenticadas |
| `CREATORS_FORBIDDEN` | 403 | Acesso negado | todas as autenticadas |
| `CREATORS_PACKAGE_NOT_FOUND` | 404 | Pacote não encontrado | `deletePackage`, `pausePackage`, `reactivatePackage`, `updatePackage` |
| `CREATORS_SHOWCASE_NOT_FOUND` | 404 | Vitrine não encontrada | `applyShowcasePhoto`, `createPackage`, `createPhotoUpload`, `getMyShowcase`, `pauseShowcase`, `publishShowcase`, `saveShowcaseMediaKit`, `saveShowcaseNetworks`, `saveShowcasePositioning`, `saveShowcaseProfile` |
| `CREATORS_PAUSE_CONFIRMATION_REQUIRED` | 409 | Salvar vai pausar a vitrine | `saveShowcaseNetworks` |
| `CREATORS_SHOWCASE_ALREADY_EXISTS` | 409 | A vitrine já existe | `startShowcase` |
| `CREATORS_CONTACT_INFO_NOT_ALLOWED` | 422 | Dados de contato não são permitidos | `createPackage`, `saveShowcaseMediaKit`, `saveShowcaseProfile`, `updatePackage` |
| `CREATORS_FOLLOWERS_OUT_OF_RANGE` | 422 | Seguidores fora da faixa aceita | `publishShowcase` |
| `CREATORS_HANDLE_INVALID` | 422 | @ inválido para a rede | `saveShowcaseNetworks` |
| `CREATORS_MAIN_NICHE_REQUIRED` | 422 | Escolha o nicho principal | `saveShowcasePositioning` |
| `CREATORS_MUNICIPALITY_NOT_FOUND` | 422 | Município não encontrado | `saveShowcaseMediaKit`, `saveShowcasePositioning` |
| `CREATORS_NETWORK_DUPLICATED` | 422 | Rede repetida | `saveShowcaseNetworks` |
| `CREATORS_NETWORK_IN_USE` | 422 | Há pacotes ligados a esta rede | `saveShowcaseNetworks` |
| `CREATORS_NICHE_NOT_AVAILABLE` | 422 | Nicho indisponível | `saveShowcasePositioning` |
| `CREATORS_PACKAGE_LIMIT_REACHED` | 422 | Limite de 10 pacotes atingido | `createPackage` |
| `CREATORS_PACKAGE_NETWORK_NOT_LINKED` | 422 | A rede não está vinculada à vitrine | `createPackage`, `updatePackage` |
| `CREATORS_PHOTO_CROP_INVALID` | 422 | Recorte fora da foto ou menor que 400 × 400 | `applyShowcasePhoto` |
| `CREATORS_PHOTO_FORMAT_NOT_SUPPORTED` | 422 | Formato de foto não aceito | `applyShowcasePhoto`, `createPhotoUpload` |
| `CREATORS_PHOTO_TOO_LARGE` | 422 | Foto maior que 5 MB | `applyShowcasePhoto`, `createPhotoUpload` |
| `CREATORS_PHOTO_TOO_SMALL` | 422 | Foto menor que 400 × 400 | `applyShowcasePhoto` |
| `CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE` | 422 | Envio expirado ou não concluído | `applyShowcasePhoto` |
| `CREATORS_PUBLISHED_MINIMUM_REQUIRED` | 422 | A vitrine publicada ficaria incompleta | `deletePackage`, `pausePackage`, `saveShowcaseNetworks` |
| `CREATORS_SHOWCASE_INCOMPLETE` | 422 | Faltam itens para publicar | `publishShowcase` |
| `CREATORS_SHOWCASE_NOT_PUBLISHED` | 422 | A vitrine ainda não foi publicada | `pauseShowcase` |
| `CREATORS_WORK_URL_NOT_SUPPORTED` | 422 | O link não é de uma publicação aceita | `saveShowcaseMediaKit` |
| `CREATORS_TOO_MANY_REQUESTS` | 429 | Muitos envios | `createPhotoUpload`, `applyShowcasePhoto` |
| `CREATORS_INTERNAL_ERROR` | 500 | Erro inesperado | todas as autenticadas |
