using Application.UseCases.Notificacao.Commands.EnviarNotificacao;
using BuildingBlocks.Events;
using BuildingBlocks.Messaging;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Messaging;

public sealed class ProcessamentoVideoAtualizadoConsumer(IServiceScopeFactory scopeFactory)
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
