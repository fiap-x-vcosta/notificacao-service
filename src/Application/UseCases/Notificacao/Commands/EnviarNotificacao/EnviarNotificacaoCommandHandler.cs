using Application.Abstractions.Clients;
using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Observability;
using Application.Templates;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.UseCases.Notificacao.Commands.EnviarNotificacao;

public sealed class EnviarNotificacaoCommandHandler(
    IEventLock eventLock,
    IInboxRepository inbox,
    IEmailOutboxRepository emailOutbox,
    IUnitOfWork unitOfWork,
    IAutenticacaoEmailClient autenticacaoClient,
    IUploadVideoClient uploadClient,
    IEmailSender emailSender,
    ILogger<EnviarNotificacaoCommandHandler> logger)
    : IRequestHandler<EnviarNotificacaoCommand>
{
    public async Task Handle(EnviarNotificacaoCommand request, CancellationToken cancellationToken)
    {
        using var scope = BeginScope(request, eventName: null);
        await using var lockHandle = await eventLock.AcquireAsync(request.EventId, cancellationToken);

        if (await inbox.ExistsAsync(request.EventId, cancellationToken))
        {
            LogIdempotente(request);
            return;
        }

        var outbox = await emailOutbox.GetByEventIdAsync(request.EventId, cancellationToken)
            ?? await CreatePendingAsync(request, cancellationToken);

        if (outbox.Status == EmailOutboxStatus.Sent)
        {
            await RegistrarInboxAsync(request.EventId, cancellationToken);
            LogIdempotente(request);
            return;
        }

        var email = await autenticacaoClient.ObterEmailAsync(outbox.UserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(email))
        {
            using (BeginScope(request, NotificacaoEventNames.AuthEmailAusente))
            {
                logger.LogWarning("E-mail do usuário não encontrado no serviço de autenticação; notificação não enviada");
            }

            throw new DomainNotFoundException("E-mail do usuário não encontrado.");
        }

        var nomeOriginal = await TryObterNomeOriginalAsync(request, cancellationToken);
        var content = EmailTemplateCatalog.Render(
            outbox.TemplateId,
            new EmailRenderModel(nomeOriginal, request.Motivo));

        try
        {
            await emailSender.SendAsync(email.Trim(), content.Subject, content.Body, cancellationToken);
        }
        catch (Exception ex)
        {
            outbox.MarkFailed(ex.Message);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            using (BeginScope(request, NotificacaoEventNames.EmailEnvioFalhou))
            {
                logger.LogError(
                    "Falha ao enviar e-mail de notificação ({TemplateId}); tipo do erro {TipoErro}",
                    request.TemplateId,
                    ex.GetType().Name);
            }

            throw;
        }

        outbox.MarkSent();
        await inbox.AddAsync(InboxMessage.Create(request.EventId, DateTimeOffset.UtcNow), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (BeginScope(request, NotificacaoEventNames.EmailEnviado))
        {
            logger.LogInformation("E-mail de notificação enviado ({TemplateId})", request.TemplateId);
        }
    }

    private void LogIdempotente(EnviarNotificacaoCommand request)
    {
        using (BeginScope(request, NotificacaoEventNames.EmailIdempotenteIgnorado))
        {
            logger.LogInformation("Notificação já processada; evento ignorado");
        }
    }

    private IDisposable? BeginScope(EnviarNotificacaoCommand request, string? eventName)
    {
        var state = new Dictionary<string, object>
        {
            ["videoId"] = request.VideoId,
            ["userId"] = request.UserId
        };

        if (eventName is not null)
        {
            state["eventName"] = eventName;
        }

        return logger.BeginScope(state);
    }

    private async Task<EmailOutboxMessage> CreatePendingAsync(
        EnviarNotificacaoCommand request,
        CancellationToken cancellationToken)
    {
        var outbox = EmailOutboxMessage.Create(request.EventId, request.UserId, request.TemplateId);

        await emailOutbox.AddAsync(outbox, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return outbox;
    }

    private async Task<string?> TryObterNomeOriginalAsync(
        EnviarNotificacaoCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var video = await uploadClient.ObterVideoAsync(request.VideoId, cancellationToken);
            return video?.NomeOriginal;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            using (BeginScope(request, NotificacaoEventNames.UploadMetaIndisponivel))
            {
                logger.LogWarning(
                    ex,
                    "Metadados do upload indisponíveis; e-mail seguirá sem o nome original do vídeo");
            }

            return null;
        }
    }

    private async Task RegistrarInboxAsync(Guid eventId, CancellationToken cancellationToken)
    {
        await inbox.AddAsync(InboxMessage.Create(eventId, DateTimeOffset.UtcNow), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
