using Domain.Enums;

namespace Domain.Entities;

public sealed class EmailOutboxMessage
{
    public Guid Id { get; private set; }

    public Guid EventId { get; private set; }

    public Guid UserId { get; private set; }

    public EmailTemplateId TemplateId { get; private set; }

    public EmailOutboxStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public string? LastError { get; private set; }

    private EmailOutboxMessage()
    {
    }

    public static EmailOutboxMessage Create(Guid eventId, Guid userId, EmailTemplateId templateId) =>
        new()
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = userId,
            TemplateId = templateId,
            Status = EmailOutboxStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public void MarkSent()
    {
        Status = EmailOutboxStatus.Sent;
        SentAt = DateTimeOffset.UtcNow;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Status = EmailOutboxStatus.Failed;
        LastError = error;
    }
}
