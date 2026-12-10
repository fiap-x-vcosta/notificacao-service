using Infrastructure.Email;

namespace UnitTests.Infrastructure;

public sealed class StubEmailSenderTests
{
    [Fact]
    public async Task SendAsync_RegistraEnvio()
    {
        // Arrange
        var sender = new StubEmailSender();
        var before = DateTimeOffset.UtcNow;

        // Act
        await sender.SendAsync("user@example.com", "assunto", "corpo");

        // Assert
        var sent = Assert.Single(sender.Sent);
        Assert.Equal("user@example.com", sent.ToEmail);
        Assert.Equal("assunto", sent.Subject);
        Assert.Equal("corpo", sent.Body);
        Assert.True(sent.SentAt >= before);
    }
}
