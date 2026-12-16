using Application.UseCases.Notificacao.Commands.EnviarNotificacao;
using BuildingBlocks.Events;
using Domain.Enums;
using Infrastructure.Messaging;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Infrastructure;

public sealed class ConsumerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly ServiceProvider _provider;

    public ConsumerTests()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => _mediator.Object);
        _provider = services.BuildServiceProvider();
    }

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

    private static UploadVideoAtualizadoData UploadData(UploadResultado resultado, UploadEtapa etapa = UploadEtapa.Triagem) =>
        new()
        {
            VideoId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Etapa = etapa,
            Resultado = resultado,
            Motivo = resultado == UploadResultado.Falha ? "arquivo inválido" : null
        };

    private static ProcessamentoVideoAtualizadoData ProcessamentoData(ProcessamentoStatus status) =>
        new()
        {
            VideoId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Status = status,
            Motivo = status == ProcessamentoStatus.Falha ? "erro ffmpeg" : null
        };

    [Fact]
    public async Task Upload_Falha_EnviaComandoFalha()
    {
        // Arrange
        var consumer = new UploadVideoAtualizadoConsumer(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<UploadVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(UploadData(UploadResultado.Falha), EventTypes.UploadVideoAtualizado);

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        Assert.Equal(EventTypes.UploadVideoAtualizado, consumer.EventType);
        _mediator.Verify(
            m => m.Send(
                It.Is<EnviarNotificacaoCommand>(c =>
                    c.EventId == envelope.EventId
                    && c.VideoId == envelope.Data.VideoId
                    && c.UserId == envelope.Data.UserId
                    && c.TemplateId == EmailTemplateId.VideoUploadFalha
                    && c.Motivo == "arquivo inválido"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Upload_Sucesso_Ignora()
    {
        // Arrange
        var consumer = new UploadVideoAtualizadoConsumer(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<UploadVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(
            UploadData(UploadResultado.Sucesso, UploadEtapa.Persistencia),
            EventTypes.UploadVideoAtualizado);

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        _mediator.Verify(
            m => m.Send(It.IsAny<EnviarNotificacaoCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(ProcessamentoStatus.Sucesso, EmailTemplateId.VideoProcessamentoSucesso)]
    [InlineData(ProcessamentoStatus.Falha, EmailTemplateId.VideoProcessamentoFalha)]
    public async Task Processamento_SucessoOuFalha_EnviaComando(ProcessamentoStatus status, EmailTemplateId templateId)
    {
        // Arrange
        var consumer = new ProcessamentoVideoAtualizadoConsumer(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<ProcessamentoVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(ProcessamentoData(status), EventTypes.ProcessamentoVideoAtualizado);

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        Assert.Equal(EventTypes.ProcessamentoVideoAtualizado, consumer.EventType);
        _mediator.Verify(
            m => m.Send(
                It.Is<EnviarNotificacaoCommand>(c => c.EventId == envelope.EventId && c.TemplateId == templateId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(ProcessamentoStatus.Iniciado)]
    [InlineData(ProcessamentoStatus.CriandoZip)]
    [InlineData(ProcessamentoStatus.Cancelado)]
    public async Task Processamento_IniciadoOuCancelado_Ignora(ProcessamentoStatus status)
    {
        // Arrange
        var consumer = new ProcessamentoVideoAtualizadoConsumer(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<ProcessamentoVideoAtualizadoConsumer>.Instance);
        var envelope = Envelope(ProcessamentoData(status), EventTypes.ProcessamentoVideoAtualizado);

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        _mediator.Verify(
            m => m.Send(It.IsAny<EnviarNotificacaoCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Upload_Sucesso_LogaStatusIgnorado()
    {
        // Arrange
        var logger = new CapturingLogger<UploadVideoAtualizadoConsumer>();
        var consumer = new UploadVideoAtualizadoConsumer(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            logger);
        var envelope = Envelope(
            UploadData(UploadResultado.Sucesso, UploadEtapa.Persistencia),
            EventTypes.UploadVideoAtualizado);

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Debug, entry.Level);
    }

    [Fact]
    public async Task Processamento_Iniciado_LogaStatusIgnorado()
    {
        // Arrange
        var logger = new CapturingLogger<ProcessamentoVideoAtualizadoConsumer>();
        var consumer = new ProcessamentoVideoAtualizadoConsumer(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            logger);
        var envelope = Envelope(
            ProcessamentoData(ProcessamentoStatus.Iniciado),
            EventTypes.ProcessamentoVideoAtualizado);

        // Act
        await consumer.HandleAsync(envelope, CancellationToken.None);

        // Assert
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Debug, entry.Level);
        Assert.Contains("Iniciado", entry.Message, StringComparison.Ordinal);
    }
}
