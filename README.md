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
| `terraform/` | Stub (recursos na Parte 4) |
| `.github/workflows/` | CI dotnet + terraform |

## Local

```bash
export NUGET_AUTH_TOKEN=…          # PAT read:packages
dotnet restore notificacao-service.sln
dotnet run --project src/Api/Api.csproj
# → http://localhost:8080/notificacao/health
# Swagger: http://localhost:8080/swagger
```
