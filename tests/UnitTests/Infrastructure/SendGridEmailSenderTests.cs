using System.Net;
using System.Text.Json;
using Application.Options;
using Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace UnitTests.Infrastructure;

public sealed class SendGridEmailSenderTests
{
    private static SendGridEmailSender CreateSender(
        FakeHttpMessageHandler handler,
        string apiKey = "SG.key",
        string fromEmail = "no-reply@fiap-x.test") =>
        new(
            new HttpClient(handler),
            Options.Create(new EmailOptions { ApiKey = apiKey, FromEmail = fromEmail, FromName = "FIAP X" }));

    [Fact]
    public async Task SendAsync_PostaPayloadComBearer()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.Accepted, "{}");
        var sender = CreateSender(handler);

        // Act
        await sender.SendAsync("user@example.com", "assunto", "corpo");

        // Assert
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(SendGridEmailSender.SendEndpoint, request.RequestUri!.ToString());
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal("SG.key", request.Headers.Authorization.Parameter);

        using var json = JsonDocument.Parse(handler.Bodies[0]!);
        var root = json.RootElement;
        Assert.Equal("assunto", root.GetProperty("subject").GetString());
        Assert.Equal("no-reply@fiap-x.test", root.GetProperty("from").GetProperty("email").GetString());
        Assert.Equal("FIAP X", root.GetProperty("from").GetProperty("name").GetString());
        Assert.Equal(
            "user@example.com",
            root.GetProperty("personalizations")[0].GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal("corpo", root.GetProperty("content")[0].GetProperty("value").GetString());
    }

    [Fact]
    public async Task SendAsync_RespostaDeErro_Lanca()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.BadRequest, "{\"errors\":[]}");
        var sender = CreateSender(handler);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync("user@example.com", "assunto", "corpo"));
        Assert.Contains("400", ex.Message);
    }

    [Theory]
    [InlineData("", "no-reply@fiap-x.test")]
    [InlineData("SG.key", "")]
    public async Task SendAsync_ConfigIncompleta_Lanca(string apiKey, string fromEmail)
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(HttpStatusCode.Accepted, "{}");
        var sender = CreateSender(handler, apiKey, fromEmail);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync("user@example.com", "assunto", "corpo"));
        Assert.Empty(handler.Requests);
    }
}
