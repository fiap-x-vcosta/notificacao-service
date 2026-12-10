using System.Net;
using System.Net.Http.Json;
using Application.Abstractions.Clients;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Clients;

public sealed class UploadVideoClient(HttpClient httpClient, IConfiguration configuration) : IUploadVideoClient
{
    public async Task<VideoMetadata?> ObterVideoAsync(Guid videoId, CancellationToken cancellationToken = default)
    {
        using var request = ServiceRequest.Create(
            $"/system/upload/videos/{videoId:D}",
            configuration["ServiceAuth:Key"]);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Upload vídeo HTTP {(int)response.StatusCode} para {videoId:D}.");
        }

        var payload = await response.Content.ReadFromJsonAsync<VideoResponse>(cancellationToken);
        return payload is null ? null : new VideoMetadata(payload.NomeOriginal);
    }

    private sealed record VideoResponse(string? NomeOriginal);
}
