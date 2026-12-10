# Guia para agentes — `notificacao-service` (FIAP X)

Serviço de notificação por e-mail (SendGrid) do sistema FIAP X. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

## Antes de mudar código

1. Não inventar requisito fora do [`docs`](https://github.com/fiap-x-vcosta/docs) + decisões já publicadas na org.
2. **Git:** nunca commit/push direto em `main` — branch → PR → merge humano (ver [`.cursor/rules/git-workflow.mdc`](.cursor/rules/git-workflow.mdc)).
3. Naming: proibida a string que combina o produto com “videos” em camel/kebab/snake. Preferir `fiap-x`, `processamento`, `midia`, `frames`, `notificacao`.
4. README autocontido na org — sem links para material fora do Git da org.
5. Canon de produto: [`fiap-x-vcosta/docs`](https://github.com/fiap-x-vcosta/docs).

## Layout

| Peça | Papel |
|------|--------|
| `src/Domain` | `InboxMessage`, `EmailOutboxMessage`, exceptions |
| `src/Application` | UseCases MediatR + ports |
| `src/Infrastructure` | EF Core, SendGrid / stub, Pub/Sub consumers, HttpClients |
| `src/Api` | Health, Swagger; Controllers `Business/` + `SystemApi/` quando existirem |
| `tests/UnitTests` | Unitários (gate Coverlet 80% line/branch por assembly) |
| `tests/IntegrationTests` | HTTP + Testcontainers Postgres |
| `docs/modelo-de-dados.md` | ER (inbox/outbox de e-mail) |
| `terraform/` | Cloud SQL + 2 subscriptions/DLQs + SM `notificacao-service-app-config` (`SendGrid__ApiKey`, `Email__FromEmail`, `Email__FromName`, `Email__UseStub`, connection string); vars sensíveis `sendgrid_api_key` / `email_from_email` |
| `k8s/` | API + worker (mesma imagem), ClusterIP, WI, HPA; sem HTTPRoute público |
| `Dockerfile` | BuildKit + secret `nuget_token`; `curl`, sem ffmpeg |
| `docker-compose.yml` | Postgres + emulador Pub/Sub + api/worker (profile `app`); `Email__UseStub=true` por padrão |
| `.github/workflows/` | `ci-dotnet` + `ci-terraform`; `build-push`; `deploy` / `tf-*` manuais |
| `nuget.config` | `building-blocks` → GitHub Packages (`%NUGET_AUTH_TOKEN%`) |

Dependências apontam para dentro. Sem comentários narrativos em C#. Sem HTTPRoute público neste serviço. Apply/destroy/deploy GCP só com confirmação humana. Smoke canônico via e2e.

## Comandos

```bash
export NUGET_AUTH_TOKEN=… # PAT read:packages (GitHub Packages)
dotnet restore notificacao-service.sln
dotnet build notificacao-service.sln -c Release
dotnet test tests/UnitTests/UnitTests.csproj -c Release \
 /p:CollectCoverage=true \
 /p:CoverletOutputFormat=cobertura \
 /p:Include=[Domain]*%2c[Application]*%2c[Infrastructure]*%2c[Api]* \
 /p:ExcludeByFile=**/Program.cs%2c**/ServiceCollectionExtensions.cs%2c**/WebApplicationExtensions.cs%2c**/Migrations/**/*.cs%2c**/AppDbContextFactory.cs \
 /p:Threshold=80 \
 /p:ThresholdType=line%2Cbranch \
 /p:ThresholdStat=minimum
dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release
```
