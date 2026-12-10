using Application.Templates;
using Domain.Enums;

namespace UnitTests.Application;

public sealed class EmailTemplateCatalogTests
{
    [Fact]
    public void Render_ProcessamentoSucessoComNome_IncluiNomeEMoldura()
    {
        // Arrange
        var model = new EmailRenderModel("aula.mp4");

        // Act
        var content = EmailTemplateCatalog.Render(EmailTemplateId.VideoProcessamentoSucesso, model);

        // Assert
        Assert.Equal("Processamento do vídeo concluído", content.Subject);
        Assert.StartsWith($"{EmailLayout.Header}\n\n", content.Body);
        Assert.EndsWith($"\n\n{EmailLayout.Footer}", content.Body);
        Assert.Contains("\"aula.mp4\"", content.Body);
        Assert.Contains("concluído", content.Body);
    }

    [Fact]
    public void Render_ProcessamentoSucessoSemNome_OmiteNome()
    {
        // Arrange & Act
        var content = EmailTemplateCatalog.Render(EmailTemplateId.VideoProcessamentoSucesso, new EmailRenderModel());

        // Assert
        Assert.DoesNotContain("\"", content.Body);
        Assert.Contains("concluído", content.Body);
    }

    [Fact]
    public void Render_ProcessamentoFalhaComNomeEMotivo_IncluiAmbos()
    {
        // Arrange
        var model = new EmailRenderModel("aula.mp4", "codec inválido");

        // Act
        var content = EmailTemplateCatalog.Render(EmailTemplateId.VideoProcessamentoFalha, model);

        // Assert
        Assert.Equal("Falha no processamento do vídeo", content.Subject);
        Assert.Contains("\"aula.mp4\"", content.Body);
        Assert.Contains("Motivo: codec inválido", content.Body);
    }

    [Fact]
    public void Render_UploadFalhaComNomeEMotivo_IncluiAmbos()
    {
        // Arrange
        var model = new EmailRenderModel("aula.mp4", "formato não suportado");

        // Act
        var content = EmailTemplateCatalog.Render(EmailTemplateId.VideoUploadFalha, model);

        // Assert
        Assert.Equal("Falha no envio do vídeo", content.Subject);
        Assert.Contains("\"aula.mp4\"", content.Body);
        Assert.Contains("Motivo: formato não suportado", content.Body);
    }

    [Theory]
    [InlineData(EmailTemplateId.VideoUploadFalha)]
    [InlineData(EmailTemplateId.VideoProcessamentoFalha)]
    public void Render_FalhaSemNomeEMotivoVazio_UsaMotivoPadrao(EmailTemplateId templateId)
    {
        // Arrange
        var model = new EmailRenderModel(" ", " ");

        // Act
        var content = EmailTemplateCatalog.Render(templateId, model);

        // Assert
        Assert.Contains($"Motivo: {EmailTemplateCatalog.MotivoPadrao}", content.Body);
        Assert.DoesNotContain("\"", content.Body);
    }

    [Fact]
    public void Render_TemplateDesconhecido_Lanca()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(
            () => EmailTemplateCatalog.Render((EmailTemplateId)99, new EmailRenderModel()));
    }
}
