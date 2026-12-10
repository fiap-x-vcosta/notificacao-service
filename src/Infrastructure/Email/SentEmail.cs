namespace Infrastructure.Email;

public sealed record SentEmail(string ToEmail, string Subject, string Body, DateTimeOffset SentAt);
