namespace Application.Options;

public sealed class HostingOptions
{
    public const string SectionName = "Hosting";

    public bool RunWorkers { get; set; } = true;

    public bool MigrateOnStartup { get; set; } = true;

    public string UploadSubscriptionId { get; set; } = "notificacao-upload-video-atualizado";

    public string ProcessamentoSubscriptionId { get; set; } = "notificacao-processamento-video-atualizado";
}
