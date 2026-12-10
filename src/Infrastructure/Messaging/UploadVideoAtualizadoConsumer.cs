using Application.UseCases.Notificacao.Commands.EnviarNotificacao;
using BuildingBlocks.Events;
using BuildingBlocks.Messaging;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Messaging;

public sealed class UploadVideoAtualizadoConsumer(IServiceScopeFactory scopeFactory)
    : IIntegrationEventConsumer<UploadVideoAtualizadoData>
{
    public string EventType => EventTypes.UploadVideoAtualizado;

    public async Task HandleAsync(
        EventEnvelope<UploadVideoAtualizadoData> envelope,
        CancellationToken cancellationToken)
    {
        if (envelope.Data.Resultado != UploadResultado.Falha)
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
                EmailTemplateId.VideoUploadFalha,
                envelope.Data.Motivo),
            cancellationToken);
    }
}
