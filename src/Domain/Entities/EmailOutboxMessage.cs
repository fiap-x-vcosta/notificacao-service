using Domain.Enums;

namespace Domain.Entities;

public sealed class EmailOutboxMessage
{
    public const int ToEmailMaxLength = 320;

    public const int NomeOriginalMaxLength = 255;

    public Guid Id { get; private set; }

    public Guid EventId { get; private set; }

    public Guid VideoId { get; private set; }

    public Guid UserId { get; private set; }

    public NotificacaoKind Kind { get; private set; }

    public string? Motivo { get; private set; }

    public string ToEmail { get; private set; } = string.Empty;

    public string? NomeOriginal { get; private set; }

    public EmailOutboxStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public string? LastError { get; private set; }

    private EmailOutboxMessage()
    {
    }

    public static EmailOutboxMessage Create(
        Guid eventId,
        Guid videoId,
        Guid userId,
        NotificacaoKind kind,
        string? motivo,
        string toEmail,
        string? nomeOriginal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);

        return new EmailOutboxMessage
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            VideoId = videoId,
            UserId = userId,
            Kind = kind,
            Motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo,
            ToEmail = toEmail.Trim(),
            NomeOriginal = string.IsNullOrWhiteSpace(nomeOriginal) ? null : nomeOriginal,
            Status = EmailOutboxStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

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
