using System.Net;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;

namespace UnitTests.Infrastructure;

public sealed class UploadVideoClientTests
{
    private static UploadVideoClient CreateClient(FakeHttpMessageHandler handler) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://upload") },
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ServiceAuth:Key"] = "key" })
                .Build());

    [Fact]
    public async Task ObterVideoAsync_Sucesso_RetornaNomeOriginal()
    {
        // Arrange
        var videoId = Guid.NewGuid();
        var handler = FakeHttpMessageHandler.Json(
            HttpStatusCode.OK,
            "{\"videoId\":\"" + videoId + "\",\"nomeOriginal\":\"aula.mp4\",\"status\":\"Sucesso\"}");

        // Act
        var video = await CreateClient(handler).ObterVideoAsync(videoId);

        // Assert
        Assert.NotNull(video);
        Assert.Equal("aula.mp4", video.NomeOriginal);
        var request = Assert.Single(handler.Requests);
        Assert.Equal($"/system/upload/videos/{videoId:D}", request.RequestUri!.AbsolutePath);
        Assert.Equal("key", request.Headers.GetValues("X-Service-Key").Single());
    }

    [Fact]
    public async Task ObterVideoAsync_NotFound_RetornaNulo()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.NotFound, "{}");

        // Act
        var video = await CreateClient(handler).ObterVideoAsync(Guid.NewGuid());

        // Assert
        Assert.Null(video);
    }

    [Fact]
    public async Task ObterVideoAsync_CorpoNulo_RetornaNulo()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.OK, "null");

        // Act
        var video = await CreateClient(handler).ObterVideoAsync(Guid.NewGuid());

        // Assert
        Assert.Null(video);
    }

    [Fact]
    public async Task ObterVideoAsync_ErroServidor_Lanca()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.BadGateway, "{}");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateClient(handler).ObterVideoAsync(Guid.NewGuid()));
    }
}
