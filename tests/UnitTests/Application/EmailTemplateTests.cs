using Application.Templates;
using Domain.Enums;

namespace UnitTests.Application;

public sealed class EmailTemplateTests
{
    [Fact]
    public void Build_SucessoComNome_IncluiNome()
    {
        // Arrange & Act
        var content = EmailTemplate.Build(NotificacaoKind.Sucesso, "aula.mp4", null);

        // Assert
        Assert.Equal("Processamento do vídeo concluído", content.Subject);
        Assert.Contains("\"aula.mp4\"", content.Body);
        Assert.Contains("concluído", content.Body);
    }

    [Fact]
    public void Build_SucessoSemNome_OmiteNome()
    {
        // Arrange & Act
        var content = EmailTemplate.Build(NotificacaoKind.Sucesso, null, null);

        // Assert
        Assert.DoesNotContain("\"", content.Body);
        Assert.Contains("concluído", content.Body);
    }

    [Fact]
    public void Build_FalhaComNomeEMotivo_IncluiAmbos()
    {
        // Arrange & Act
        var content = EmailTemplate.Build(NotificacaoKind.Falha, "aula.mp4", "codec inválido");

        // Assert
        Assert.Equal("Falha no processamento do vídeo", content.Subject);
        Assert.Contains("\"aula.mp4\"", content.Body);
        Assert.Contains("Motivo: codec inválido", content.Body);
    }

    [Fact]
    public void Build_FalhaSemNomeEMotivoVazio_UsaMotivoPadrao()
    {
        // Arrange & Act
        var content = EmailTemplate.Build(NotificacaoKind.Falha, " ", " ");

        // Assert
        Assert.Contains($"Motivo: {EmailTemplate.MotivoPadrao}", content.Body);
        Assert.DoesNotContain("\"", content.Body);
    }
}
