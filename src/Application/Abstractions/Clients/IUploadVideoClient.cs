namespace Application.Abstractions.Clients;

public sealed record VideoMetadata(string? NomeOriginal);

public interface IUploadVideoClient
{
    Task<VideoMetadata?> ObterVideoAsync(Guid videoId, CancellationToken cancellationToken = default);
}
