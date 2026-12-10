using Domain.Enums;

namespace Application.Templates;

public static class EmailTemplateCatalog
{
    public const string MotivoPadrao = "Motivo não informado.";

    public static EmailContent Render(EmailTemplateId templateId, EmailRenderModel model) =>
        templateId switch
        {
            EmailTemplateId.VideoUploadFalha => RenderVideoUploadFalha(model),
            EmailTemplateId.VideoProcessamentoSucesso => RenderVideoProcessamentoSucesso(model),
            EmailTemplateId.VideoProcessamentoFalha => RenderVideoProcessamentoFalha(model),
            _ => throw new ArgumentOutOfRangeException(nameof(templateId), templateId, "Template de e-mail desconhecido.")
        };

    private static EmailContent RenderVideoUploadFalha(EmailRenderModel model) =>
        new(
            "Falha no envio do vídeo",
            EmailLayout.Wrap(
                $"Não foi possível receber o seu vídeo{Quoted(model.NomeOriginal)}.\n\nMotivo: {MotivoOrDefault(model.Motivo)}"));

    private static EmailContent RenderVideoProcessamentoSucesso(EmailRenderModel model) =>
        new(
            "Processamento do vídeo concluído",
            EmailLayout.Wrap($"O processamento do seu vídeo{Quoted(model.NomeOriginal)} foi concluído."));

    private static EmailContent RenderVideoProcessamentoFalha(EmailRenderModel model) =>
        new(
            "Falha no processamento do vídeo",
            EmailLayout.Wrap(
                $"Não foi possível processar o seu vídeo{Quoted(model.NomeOriginal)}.\n\nMotivo: {MotivoOrDefault(model.Motivo)}"));

    private static string Quoted(string? nomeOriginal) =>
        string.IsNullOrWhiteSpace(nomeOriginal) ? string.Empty : $" \"{nomeOriginal}\"";

    private static string MotivoOrDefault(string? motivo) =>
        string.IsNullOrWhiteSpace(motivo) ? MotivoPadrao : motivo;
}
