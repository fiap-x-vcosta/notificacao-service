using Application.Abstractions.Clients;
using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Templates;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.UseCases.Notificacao.Commands.EnviarNotificacao;

public sealed class EnviarNotificacaoCommandHandler(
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
        if (await inbox.ExistsAsync(request.EventId, cancellationToken))
        {
            return;
        }

        var outbox = await emailOutbox.GetByEventIdAsync(request.EventId, cancellationToken)
            ?? await CreatePendingAsync(request, cancellationToken);

        if (outbox.Status == EmailOutboxStatus.Sent)
        {
            await RegistrarInboxAsync(request.EventId, cancellationToken);
            return;
        }

        var email = await autenticacaoClient.ObterEmailAsync(outbox.UserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainNotFoundException("E-mail do usuário não encontrado.");
        }

        var nomeOriginal = await TryObterNomeOriginalAsync(request.VideoId, cancellationToken);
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
            throw;
        }

        outbox.MarkSent();
        await inbox.AddAsync(InboxMessage.Create(request.EventId, DateTimeOffset.UtcNow), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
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

    private async Task<string?> TryObterNomeOriginalAsync(Guid videoId, CancellationToken cancellationToken)
    {
        try
        {
            var video = await uploadClient.ObterVideoAsync(videoId, cancellationToken);
            return video?.NomeOriginal;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Metadados do upload indisponíveis para {VideoId}", videoId);
            return null;
        }
    }

    private async Task RegistrarInboxAsync(Guid eventId, CancellationToken cancellationToken)
    {
        await inbox.AddAsync(InboxMessage.Create(eventId, DateTimeOffset.UtcNow), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
