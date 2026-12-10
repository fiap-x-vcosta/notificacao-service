using System.Net;
using System.Net.Http.Json;
using Application.Abstractions.Clients;
using BuildingBlocks.Http.Auth;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Clients;

public sealed class AutenticacaoEmailClient(HttpClient httpClient, IConfiguration configuration)
    : IAutenticacaoEmailClient
{
    public async Task<string?> ObterEmailAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var request = ServiceRequest.Create(
            $"/system/autenticacao/usuarios/{userId:D}/email",
            configuration["ServiceAuth:Key"]);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Autenticação e-mail HTTP {(int)response.StatusCode} para o usuário {userId:D}.");
        }

        var payload = await response.Content.ReadFromJsonAsync<EmailResponse>(cancellationToken);
        return payload?.Email;
    }

    private sealed record EmailResponse(string? Email);
}
