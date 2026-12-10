using Domain.Enums;

namespace Application.Templates;

public sealed record EmailContent(string Subject, string Body);

public static class EmailTemplate
{
    public const string MotivoPadrao = "Motivo não informado.";

    public static EmailContent Build(NotificacaoKind kind, string? nomeOriginal, string? motivo) =>
        kind == NotificacaoKind.Sucesso
            ? BuildSucesso(nomeOriginal)
            : BuildFalha(nomeOriginal, motivo);

    private static EmailContent BuildSucesso(string? nomeOriginal)
    {
        var body = string.IsNullOrWhiteSpace(nomeOriginal)
            ? "Olá,\n\nO processamento do seu vídeo foi concluído.\n\nEquipe FIAP X"
            : $"Olá,\n\nO processamento do seu vídeo \"{nomeOriginal}\" foi concluído.\n\nEquipe FIAP X";

        return new EmailContent("Processamento do vídeo concluído", body);
    }

    private static EmailContent BuildFalha(string? nomeOriginal, string? motivo)
    {
        var motivoTexto = string.IsNullOrWhiteSpace(motivo) ? MotivoPadrao : motivo;
        var body = string.IsNullOrWhiteSpace(nomeOriginal)
            ? $"Olá,\n\nNão foi possível processar o seu vídeo.\n\nMotivo: {motivoTexto}\n\nEquipe FIAP X"
            : $"Olá,\n\nNão foi possível processar o seu vídeo \"{nomeOriginal}\".\n\nMotivo: {motivoTexto}\n\nEquipe FIAP X";

        return new EmailContent("Falha no processamento do vídeo", body);
    }
}
