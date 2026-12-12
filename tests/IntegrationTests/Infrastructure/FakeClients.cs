using System.Collections.Concurrent;
using Application.Abstractions.Clients;

namespace IntegrationTests.Infrastructure;

public sealed class FakeAutenticacaoEmailClient : IAutenticacaoEmailClient
{
    public ConcurrentDictionary<Guid, string> Emails { get; } = new();

    public TimeSpan Atraso { get; set; } = TimeSpan.Zero;

    public async Task<string?> ObterEmailAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (Atraso > TimeSpan.Zero)
        {
            await Task.Delay(Atraso, cancellationToken);
        }

        return Emails.TryGetValue(userId, out var email) ? email : null;
    }
}

public sealed class FakeUploadVideoClient : IUploadVideoClient
{
    public ConcurrentDictionary<Guid, string> Nomes { get; } = new();

    public Task<VideoMetadata?> ObterVideoAsync(Guid videoId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Nomes.TryGetValue(videoId, out var nome) ? new VideoMetadata(nome) : null);
}
