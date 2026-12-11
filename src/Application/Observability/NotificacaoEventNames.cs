namespace Application.Observability;

public static class NotificacaoEventNames
{
    public const string EmailEnviado = "notificacao.email.enviado";

    public const string EmailEnvioFalhou = "notificacao.email.envio_falhou";

    public const string EmailStatusIgnorado = "notificacao.email.status_ignorado";

    public const string EmailIdempotenteIgnorado = "notificacao.email.idempotente_ignorado";

    public const string UploadMetaIndisponivel = "notificacao.upload_meta.indisponivel";

    public const string AuthEmailAusente = "notificacao.auth.email_ausente";
}
