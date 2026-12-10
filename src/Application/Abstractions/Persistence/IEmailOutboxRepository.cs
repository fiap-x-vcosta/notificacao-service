using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IEmailOutboxRepository
{
    Task<EmailOutboxMessage?> GetByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default);

    Task AddAsync(EmailOutboxMessage message, CancellationToken cancellationToken = default);
}
