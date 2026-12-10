# Modelo de dados — `notificacao-service`

Persistência: PostgreSQL (Cloud SQL na GCP; Postgres local nos testes). Inbox/outbox de e-mail conforme [ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md) e [ADR 005](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/005-sendgrid.md).

ER detalhado (Inbox + EmailOutbox) na Parte 3.
