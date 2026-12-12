using BuildingBlocks.Events;
using Domain.Enums;
using Infrastructure.Database;
using Infrastructure.Email;
using Infrastructure.Messaging;
using IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class NotificacaoFlowTests(CustomWebApplicationFactory factory)
{
    private static EventEnvelope<T> Envelope<T>(T data, string type) =>
        new()
        {
            EventId = Guid.NewGuid(),
            Type = type,
            Version = EventVersions.Current,
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = Guid.NewGuid().ToString("N"),
            Data = data
        };

    private (Guid UserId, Guid VideoId, string Email) SeedUsuario(string email, string? nome)
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        factory.Autenticacao.Emails[userId] = email;
        if (nome is not null)
        {
            factory.Upload.Nomes[videoId] = nome;
        }

        return (userId, videoId, email);
    }

    [Fact]
    public async Task ProcessamentoSucesso_EntregaSimultaneaDoMesmoEvento_EnviaUmUnicoEmail()
    {
        // Arrange
        var (userId, videoId, email) = SeedUsuario($"{Guid.NewGuid():N}@example.com", "aula.mp4");
        var scopeFactory = factory.Services.GetRequiredService<IServiceScopeFactory>();
        var consumerA = new ProcessamentoVideoAtualizadoConsumer(
            scopeFactory,
            NullLogger<ProcessamentoVideoAtualizadoConsumer>.Instance);
        var consumerB = new ProcessamentoVideoAtualizadoConsumer(
            scopeFactory,
            NullLogger<ProcessamentoVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(
            new ProcessamentoVideoAtualizadoData { VideoId = videoId, UserId = userId, Status = ProcessamentoStatus.Sucesso },
            EventTypes.ProcessamentoVideoAtualizado);
        var stub = factory.Services.GetRequiredService<StubEmailSender>();
        factory.Autenticacao.Atraso = TimeSpan.FromMilliseconds(400);

        try
        {
            // Act
            await Task.WhenAll(
                consumerA.HandleAsync(envelope, CancellationToken.None),
                consumerB.HandleAsync(envelope, CancellationToken.None));
        }
        finally
        {
            factory.Autenticacao.Atraso = TimeSpan.Zero;
        }

        // Assert
        Assert.Single(stub.Sent, s => s.ToEmail == email);
    }

    [Fact]
    public async Task ProcessamentoSucesso_EnviaEmailRegistraOutboxEInboxEIgnoraReentrega()
    {
        // Arrange
        var (userId, videoId, email) = SeedUsuario($"{Guid.NewGuid():N}@example.com", "aula.mp4");
        var consumer = new ProcessamentoVideoAtualizadoConsumer(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<ProcessamentoVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(
            new ProcessamentoVideoAtualizadoData { VideoId = videoId, UserId = userId, Status = ProcessamentoStatus.Sucesso },
            EventTypes.ProcessamentoVideoAtualizado);
        var stub = factory.Services.GetRequiredService<StubEmailSender>();

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        var sent = Assert.Single(stub.Sent, s => s.ToEmail == email);
        Assert.Contains("aula.mp4", sent.Body);
        Assert.DoesNotContain(videoId.ToString(), sent.Body);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var outbox = await db.EmailOutboxMessages.SingleAsync(e => e.EventId == envelope.EventId);
        Assert.Equal(EmailOutboxStatus.Sent, outbox.Status);
        Assert.Equal(EmailTemplateId.VideoProcessamentoSucesso, outbox.TemplateId);
        Assert.Equal(userId, outbox.UserId);
        Assert.NotNull(outbox.SentAt);
        Assert.True(await db.InboxMessages.AnyAsync(i => i.EventId == envelope.EventId));
    }

    [Fact]
    public async Task UploadFalha_EnviaEmailComMotivoSemNomeQuandoUploadNaoResponde()
    {
        // Arrange
        var (userId, videoId, email) = SeedUsuario($"{Guid.NewGuid():N}@example.com", nome: null);
        var consumer = new UploadVideoAtualizadoConsumer(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<UploadVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(
            new UploadVideoAtualizadoData
            {
                VideoId = videoId,
                UserId = userId,
                Etapa = UploadEtapa.Triagem,
                Resultado = UploadResultado.Falha,
                Motivo = "formato não suportado"
            },
            EventTypes.UploadVideoAtualizado);
        var stub = factory.Services.GetRequiredService<StubEmailSender>();

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        var sent = Assert.Single(stub.Sent, s => s.ToEmail == email);
        Assert.Equal("Falha no envio do vídeo", sent.Subject);
        Assert.Contains("formato não suportado", sent.Body);
        Assert.DoesNotContain(videoId.ToString(), sent.Body);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var outbox = await db.EmailOutboxMessages.SingleAsync(e => e.EventId == envelope.EventId);
        Assert.Equal(EmailTemplateId.VideoUploadFalha, outbox.TemplateId);
        Assert.Equal(EmailOutboxStatus.Sent, outbox.Status);
    }

    [Fact]
    public async Task ProcessamentoCancelado_NaoEnviaEmail()
    {
        // Arrange
        var (userId, videoId, email) = SeedUsuario($"{Guid.NewGuid():N}@example.com", "aula.mp4");
        var consumer = new ProcessamentoVideoAtualizadoConsumer(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<ProcessamentoVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(
            new ProcessamentoVideoAtualizadoData { VideoId = videoId, UserId = userId, Status = ProcessamentoStatus.Cancelado },
            EventTypes.ProcessamentoVideoAtualizado);
        var stub = factory.Services.GetRequiredService<StubEmailSender>();

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        Assert.DoesNotContain(stub.Sent, s => s.ToEmail == email);
    }
}
