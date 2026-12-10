using Application.Abstractions.Persistence;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database.Repositories;

public sealed class EmailOutboxRepository(AppDbContext db) : IEmailOutboxRepository
{
    public Task<EmailOutboxMessage?> GetByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        db.EmailOutboxMessages.FirstOrDefaultAsync(e => e.EventId == eventId, cancellationToken);

    public Task AddAsync(EmailOutboxMessage message, CancellationToken cancellationToken = default)
    {
        db.EmailOutboxMessages.Add(message);
        return Task.CompletedTask;
    }
}
