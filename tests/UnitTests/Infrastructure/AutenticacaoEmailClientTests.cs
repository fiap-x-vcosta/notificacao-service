using System.Net;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;

namespace UnitTests.Infrastructure;

public sealed class AutenticacaoEmailClientTests
{
    private static AutenticacaoEmailClient CreateClient(FakeHttpMessageHandler handler, string? serviceKey = "key") =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://autenticacao") },
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ServiceAuth:Key"] = serviceKey })
                .Build());

    [Fact]
    public async Task ObterEmailAsync_Sucesso_RetornaEmailComServiceKey()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.OK, "{\"email\":\"user@example.com\"}");

        // Act
        var email = await CreateClient(handler).ObterEmailAsync(userId);

        // Assert
        Assert.Equal("user@example.com", email);
        var request = Assert.Single(handler.Requests);
        Assert.Equal($"/system/autenticacao/usuarios/{userId:D}/email", request.RequestUri!.AbsolutePath);
        Assert.Equal("key", request.Headers.GetValues("X-Service-Key").Single());
    }

    [Fact]
    public async Task ObterEmailAsync_SemServiceKey_NaoEnviaHeader()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.OK, "{\"email\":\"user@example.com\"}");

        // Act
        await CreateClient(handler, serviceKey: null).ObterEmailAsync(Guid.NewGuid());

        // Assert
        Assert.False(Assert.Single(handler.Requests).Headers.Contains("X-Service-Key"));
    }

    [Fact]
    public async Task ObterEmailAsync_NotFound_RetornaNulo()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.NotFound, "{}");

        // Act
        var email = await CreateClient(handler).ObterEmailAsync(Guid.NewGuid());

        // Assert
        Assert.Null(email);
    }

    [Fact]
    public async Task ObterEmailAsync_ErroServidor_Lanca()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.InternalServerError, "{}");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateClient(handler).ObterEmailAsync(Guid.NewGuid()));
    }
}
