using Domain.Entities;
using Domain.Enums;

namespace UnitTests.Domain.Entities;

public sealed class EmailOutboxMessageTests
{
    private static EmailOutboxMessage CreateSample(
        NotificacaoKind kind = NotificacaoKind.Sucesso,
        string? motivo = null,
        string toEmail = " user@example.com ",
        string? nomeOriginal = "aula.mp4") =>
        EmailOutboxMessage.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), kind, motivo, toEmail, nomeOriginal);

    [Fact]
    public void Create_DefineCamposEStatusPending()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var before = DateTimeOffset.UtcNow;

        // Act
        var message = EmailOutboxMessage.Create(
            eventId, videoId, userId, NotificacaoKind.Falha, "codec inválido", " user@example.com ", "aula.mp4");

        // Assert
        Assert.NotEqual(Guid.Empty, message.Id);
        Assert.Equal(eventId, message.EventId);
        Assert.Equal(videoId, message.VideoId);
        Assert.Equal(userId, message.UserId);
        Assert.Equal(NotificacaoKind.Falha, message.Kind);
        Assert.Equal("codec inválido", message.Motivo);
        Assert.Equal("user@example.com", message.ToEmail);
        Assert.Equal("aula.mp4", message.NomeOriginal);
        Assert.Equal(EmailOutboxStatus.Pending, message.Status);
        Assert.True(message.CreatedAt >= before);
        Assert.Null(message.SentAt);
        Assert.Null(message.LastError);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MotivoENomeVazios_ViramNulos(string? valor)
    {
        // Arrange & Act
        var message = CreateSample(motivo: valor, nomeOriginal: valor);

        // Assert
        Assert.Null(message.Motivo);
        Assert.Null(message.NomeOriginal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_ToEmailInvalido_Lanca(string? toEmail)
    {
        // Arrange & Act & Assert
        Assert.ThrowsAny<ArgumentException>(() => CreateSample(toEmail: toEmail!));
    }

    [Fact]
    public void MarkSent_DefineStatusSentESentAtELimpaErro()
    {
        // Arrange
        var message = CreateSample();
        message.MarkFailed("timeout");

        // Act
        message.MarkSent();

        // Assert
        Assert.Equal(EmailOutboxStatus.Sent, message.Status);
        Assert.NotNull(message.SentAt);
        Assert.Null(message.LastError);
    }

    [Fact]
    public void MarkFailed_DefineStatusFailedEErro()
    {
        // Arrange
        var message = CreateSample();

        // Act
        message.MarkFailed("sendgrid 500");

        // Assert
        Assert.Equal(EmailOutboxStatus.Failed, message.Status);
        Assert.Equal("sendgrid 500", message.LastError);
        Assert.Null(message.SentAt);
    }
}
