namespace Application.Abstractions.Persistence;

public interface IEventLock
{
    Task<IAsyncDisposable> AcquireAsync(Guid eventId, CancellationToken cancellationToken = default);
}
