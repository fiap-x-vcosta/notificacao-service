namespace Application.Abstractions.Clients;

public interface IAutenticacaoEmailClient
{
    Task<string?> ObterEmailAsync(Guid userId, CancellationToken cancellationToken = default);
}
