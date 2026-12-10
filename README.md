# notificacao-service

Serviço de notificação por e-mail (SendGrid) do sistema FIAP X. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs) — [ADR 005](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/005-sendgrid.md), [ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md).

## Escopo

- Consome `upload-video-atualizado` (`resultado=falha`) e `processamento-video-atualizado` (`sucesso` \| `falha`)
- Resolve e-mail via `autenticacao`/`userId`; enriquece metadados via SystemApi do `upload`
- Templates de sucesso e falha (com motivo); **sem** e-mail em cancelamento
- Inbox idempotente por `eventId` + outbox de e-mail
- Persistência em **PostgreSQL** / Cloud SQL
- **Sem smoke próprio** — smoke via orquestração e2e
- **Sem HTTPRoute público** — ClusterIP interno

## Endpoints (esqueleto)

| Método | Path | Auth |
|--------|------|------|
| `GET` | `/notificacao/health` | anônimo |

Consumers Pub/Sub e adapters SendGrid entram nas próximas partes.

## Layout

| Peça | Papel |
|------|--------|
| `src/Domain` | Exceptions (+ Inbox/EmailOutbox na Parte 3) |
| `src/Application` | Ports / casos de uso |
| `src/Infrastructure` | DI e adapters |
| `src/Api` | Health, Swagger; Controllers quando existirem |
| `docs/modelo-de-dados.md` | ER do serviço |
| `tests/UnitTests` | Gate Coverlet ≥ 80% line/branch |
| `tests/IntegrationTests` | HTTP |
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
