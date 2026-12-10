# notificacao-service

Serviço de notificação por e-mail (SendGrid) do sistema FIAP X. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs) — [ADR 005](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/005-sendgrid.md), [ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md).

## Escopo

- Consome `upload-video-atualizado` (somente `resultado=falha`) e `processamento-video-atualizado` (somente `status=sucesso` \| `falha`); `iniciado` e `cancelado` são ignorados
- Resolve o e-mail via `autenticacao` (`GET /system/autenticacao/usuarios/{userId}/email`, header `X-Service-Key`) a cada tentativa de envio; não é persistido
- Enriquece o nome do arquivo via `upload` (`GET /system/upload/videos/{videoId}`, header `X-Service-Key`) a cada tentativa; se indisponível, envia sem o nome; não é persistido
- Templates em português por `EmailTemplateId` (`VideoUploadFalha`, `VideoProcessamentoSucesso`, `VideoProcessamentoFalha`); falhas incluem o motivo do evento; o `videoId` nunca aparece no corpo
- Inbox por `eventId` gravado **após** o envio bem-sucedido + `email_outbox` genérico (`eventId`, `userId`, `templateId`, status; `Pending` → `Sent` \| `Failed`, `eventId` único)
- Falha de envio ou e-mail não resolvido: exceção, mensagem sofre nack e é reentregue
- Envio por **SendGrid** (`POST https://api.sendgrid.com/v3/mail/send`) ou `StubEmailSender` (sem HTTP) quando `Email:UseStub=true`
- Persistência em **PostgreSQL** / Cloud SQL; migrations aplicadas na subida (`Hosting:MigrateOnStartup`)
- **Sem smoke próprio** — smoke via orquestração e2e
- **Sem HTTPRoute público** — ClusterIP interno

## Endpoints

| Método | Path | Auth |
|--------|------|------|
| `GET` | `/notificacao/health` | anônimo (`200 OK` com banco; `503` sem) |

## Configuração

- `ConnectionStrings:DefaultConnection`
- `ServiceAuth:Key`: chave enviada em `X-Service-Key` às SystemApis
- `Autenticacao:BaseUrl`, `Upload:BaseUrl`
- `Email:UseStub`: `true` em Development e Testing; `false` usa SendGrid
- `SendGrid:ApiKey`, `Email:FromEmail`, `Email:FromName`
- `PubSub:ProjectId`, `PubSub:UseInMemory` (sempre em memória em Testing)
- `Hosting:RunWorkers`, `Hosting:MigrateOnStartup`
- `Hosting:UploadSubscriptionId` (padrão `notificacao-upload-video-atualizado`)
- `Hosting:ProcessamentoSubscriptionId` (padrão `notificacao-processamento-video-atualizado`)

## Layout

| Peça | Papel |
|------|--------|
| `src/Domain` | `InboxMessage`, `EmailOutboxMessage`, exceptions |
| `src/Application` | `EnviarNotificacao` (MediatR), ports, templates, options |
| `src/Infrastructure` | EF Core, consumers Pub/Sub, clients HTTP, SendGrid/stub |
| `src/Api` | Health, Swagger; Controllers quando existirem |
| `docs/modelo-de-dados.md` | ER do serviço |
| `tests/UnitTests` | Gate Coverlet ≥ 80% line/branch |
| `tests/IntegrationTests` | HTTP + Testcontainers Postgres |
| `terraform/` | Cloud SQL `notificacao-service-pg`, 2 subscriptions + DLQs, Secret Manager `notificacao-service-app-config` |
| `k8s/` | `notificacao-service` (API) + `notificacao-worker` (mesma imagem), ClusterIP, WI, HPA; sem HTTPRoute |
| `Dockerfile` | BuildKit + secret `nuget_token`; `curl` para healthcheck, sem ffmpeg |
| `docker-compose.yml` | Postgres + emulador Pub/Sub + api/worker (profile `app`) |
| `.github/workflows/` | `ci-dotnet` + `ci-terraform`; `build-push`; `deploy` / `tf-apply` / `tf-destroy` manuais |

## Infra (GCP)

- Cloud SQL PostgreSQL 16 `notificacao-service-pg` (IP privado), database e usuário `notificacao`, usuário `notificacao_provisioner` para grants
- Subscriptions `notificacao-upload-video-atualizado` (tópico `upload-video-atualizado`) e `notificacao-processamento-video-atualizado` (tópico `processamento-video-atualizado`), cada uma com DLQ `<subscription>-dlq`
- A SA de runtime `notificacao-service` é `subscriber` nas duas subscriptions; o agente do Pub/Sub é `publisher` nas DLQs e `subscriber` nas subscriptions; sem `publisher` nos tópicos do catálogo
- Sem buckets
- Entrada: nenhuma rota pública (ClusterIP `notificacao-service`, porta 80); smoke via e2e

### Secret Manager `notificacao-service-app-config`

JSON aplicado pelo `deploy` como Secret Kubernetes:

- `ConnectionStrings__DefaultConnection`
- `SendGrid__ApiKey`
- `Email__FromEmail`
- `Email__FromName`
- `Email__UseStub` (`"false"`)

`ServiceAuth__Key` vem do org secret `SERVICE_AUTH_KEY`; `DD_API_KEY` do org secret homônimo.

### Variáveis sensíveis do Terraform

Defaults vazios permitem `plan`/CI. No **apply** real da demo, passe o remetente verificado e a API key (nunca no Git):

- `sendgrid_api_key`
- `email_from_email`
- `email_from_name` (opcional; padrão `FIAP X`)

```bash
cd terraform
terraform apply \
  -var="sendgrid_api_key=…" \
  -var="email_from_email=remetente@verificado.exemplo"
# ou: terraform.tfvars local (ignorado pelo Git) / TF_VAR_sendgrid_api_key e TF_VAR_email_from_email
```

Sem esses valores o Secret Manager fica com chave/remetente vazios e o envio real falha até um apply (ou edição manual do JSON) com os valores corretos.

## Compose

```bash
cp .env.example .env
export NUGET_AUTH_TOKEN=…
docker compose up -d db pubsub pubsub-init
docker compose --profile app up -d --build
curl -fsS http://localhost:8085/notificacao/health
```

- `Email__UseStub=true` por padrão (`EMAIL_USE_STUB`); nenhum e-mail real é enviado
- SendGrid real: `EMAIL_USE_STUB=false`, `SENDGRID_API_KEY` e `EMAIL_FROM_EMAIL` (remetente verificado) no `.env`
- `AUTENTICACAO_BASE_URL` e `UPLOAD_BASE_URL` apontam por padrão para `host.docker.internal:8081` e `:8082`
- Portas no host: API `8085`, Postgres `5435`, emulador Pub/Sub `8087`

## Local

```bash
export NUGET_AUTH_TOKEN=…          # PAT read:packages
dotnet restore notificacao-service.sln
dotnet run --project src/Api/Api.csproj
# → http://localhost:8080/notificacao/health
# Swagger: http://localhost:8080/swagger
```
