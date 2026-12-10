using System.Collections.Concurrent;
using Application.Abstractions.Email;

namespace Infrastructure.Email;

public sealed class StubEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public IReadOnlyCollection<SentEmail> Sent => _sent.ToArray();

    public Task SendAsync(
        string toEmail,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(new SentEmail(toEmail, subject, body, DateTimeOffset.UtcNow));
        return Task.CompletedTask;
    }
}
