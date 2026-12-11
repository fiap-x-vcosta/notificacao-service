using Application.Observability;
using Application.UseCases.Notificacao.Commands.EnviarNotificacao;
using BuildingBlocks.Events;
using BuildingBlocks.Http.Logging;
using BuildingBlocks.Messaging;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Messaging;

public sealed class UploadVideoAtualizadoConsumer(
    IServiceScopeFactory scopeFactory,
    ILogger<UploadVideoAtualizadoConsumer> logger)
    : IIntegrationEventConsumer<UploadVideoAtualizadoData>
{
    public string EventType => EventTypes.UploadVideoAtualizado;

    public async Task HandleAsync(
        EventEnvelope<UploadVideoAtualizadoData> envelope,
        CancellationToken cancellationToken)
    {
        if (envelope.Data.Resultado != UploadResultado.Falha)
        {
            using (LogEnrichment.Push(
                       userId: envelope.Data.UserId,
                       videoId: envelope.Data.VideoId,
                       eventName: NotificacaoEventNames.EmailStatusIgnorado))
            {
                logger.LogInformation(
                    "Evento de upload ignorado; resultado {Resultado} não gera notificação",
                    envelope.Data.Resultado);
            }

            return;
        }

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(
            new EnviarNotificacaoCommand(
                envelope.EventId,
                envelope.Data.VideoId,
                envelope.Data.UserId,
                EmailTemplateId.VideoUploadFalha,
                envelope.Data.Motivo),
            cancellationToken);
    }
}
