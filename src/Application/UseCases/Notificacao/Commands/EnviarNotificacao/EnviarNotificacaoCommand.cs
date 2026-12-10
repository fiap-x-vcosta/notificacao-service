using Domain.Enums;
using MediatR;

namespace Application.UseCases.Notificacao.Commands.EnviarNotificacao;

public sealed record EnviarNotificacaoCommand(
    Guid EventId,
    Guid VideoId,
    Guid UserId,
    NotificacaoKind Kind,
    string? Motivo) : IRequest;
