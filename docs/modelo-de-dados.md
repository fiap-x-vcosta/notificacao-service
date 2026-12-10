# Modelo de dados — `notificacao-service`

Persistência: PostgreSQL (Cloud SQL na GCP; Postgres local nos testes). Inbox/outbox de e-mail conforme [ADR 003](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/003-outbox-inbox.md) e [ADR 005](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/005-sendgrid.md).

## ER

```mermaid
erDiagram
    INBOX {
        uuid event_id PK
        timestamptz processed_at
    }
    EMAIL_OUTBOX {
        uuid id PK
        uuid event_id UK
        uuid user_id
        smallint template_id
        smallint status
        timestamptz created_at
        timestamptz sent_at
        text last_error
    }
```

Não há FK entre as tabelas: `inbox.event_id` e `email_outbox.event_id` referenciam o mesmo `eventId` do envelope do evento.

## `inbox`

- `event_id`: PK; `eventId` do evento já processado com envio concluído.
- `processed_at`: instante do registro.

Regra: o registro é gravado **depois** do envio bem-sucedido, na mesma transação que marca o outbox como `Sent`.

## `email_outbox`

- `id`: PK.
- `event_id`: único; um e-mail por evento.
- `user_id`: usuário destinatário; o e-mail é resolvido via `autenticacao` a cada tentativa de envio e não é persistido.
- `template_id`: template do e-mail — `1` = `VideoUploadFalha`, `2` = `VideoProcessamentoSucesso`, `3` = `VideoProcessamentoFalha`.
- `status`: `1` = `Pending`, `2` = `Sent`, `3` = `Failed`.
- `created_at`: criação do registro.
- `sent_at`: instante do envio; só em `Sent`.
- `last_error`: último erro de envio; só em `Failed`.

Índices: único em `event_id`; `status`.

O motivo, o nome do arquivo e o e-mail não são persistidos: o motivo vem do evento e o nome é obtido no `upload` (melhor esforço) em cada tentativa de envio.

Transições: `Pending` → `Sent` | `Failed`; `Failed` → `Sent` em reentrega do evento.
