using Domain.Enums;
using MediatR;

namespace Application.UseCases.Notificacao.Commands.EnviarNotificacao;

public sealed record EnviarNotificacaoCommand(
    Guid EventId,
    Guid VideoId,
    Guid UserId,
    EmailTemplateId TemplateId,
    string? Motivo) : IRequest;
