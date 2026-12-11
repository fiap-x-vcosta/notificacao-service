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

public sealed class ProcessamentoVideoAtualizadoConsumer(
    IServiceScopeFactory scopeFactory,
    ILogger<ProcessamentoVideoAtualizadoConsumer> logger)
    : IIntegrationEventConsumer<ProcessamentoVideoAtualizadoData>
{
    public string EventType => EventTypes.ProcessamentoVideoAtualizado;

    public async Task HandleAsync(
        EventEnvelope<ProcessamentoVideoAtualizadoData> envelope,
        CancellationToken cancellationToken)
    {
        var templateId = envelope.Data.Status switch
        {
            ProcessamentoStatus.Sucesso => EmailTemplateId.VideoProcessamentoSucesso,
            ProcessamentoStatus.Falha => EmailTemplateId.VideoProcessamentoFalha,
            _ => (EmailTemplateId?)null
        };

        if (templateId is null)
        {
            using (LogEnrichment.Push(
                       userId: envelope.Data.UserId,
                       videoId: envelope.Data.VideoId,
                       eventName: NotificacaoEventNames.EmailStatusIgnorado))
            {
                logger.LogInformation(
                    "Evento de processamento ignorado; status {Status} não gera notificação",
                    envelope.Data.Status);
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
                templateId.Value,
                envelope.Data.Motivo),
            cancellationToken);
    }
}
