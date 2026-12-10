using Domain.Entities;
using Domain.Enums;

namespace UnitTests.Domain.Entities;

public sealed class EmailOutboxMessageTests
{
    private static EmailOutboxMessage CreateSample(
        EmailTemplateId templateId = EmailTemplateId.VideoProcessamentoSucesso) =>
        EmailOutboxMessage.Create(Guid.NewGuid(), Guid.NewGuid(), templateId);

    [Fact]
    public void Create_DefineCamposEStatusPending()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var before = DateTimeOffset.UtcNow;

        // Act
        var message = EmailOutboxMessage.Create(eventId, userId, EmailTemplateId.VideoUploadFalha);

        // Assert
        Assert.NotEqual(Guid.Empty, message.Id);
        Assert.Equal(eventId, message.EventId);
        Assert.Equal(userId, message.UserId);
        Assert.Equal(EmailTemplateId.VideoUploadFalha, message.TemplateId);
        Assert.Equal(EmailOutboxStatus.Pending, message.Status);
        Assert.True(message.CreatedAt >= before);
        Assert.Null(message.SentAt);
        Assert.Null(message.LastError);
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
