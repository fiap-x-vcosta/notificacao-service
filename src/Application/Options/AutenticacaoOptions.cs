namespace Application.Options;

public sealed class AutenticacaoOptions
{
    public const string SectionName = "Autenticacao";

    public string BaseUrl { get; set; } = string.Empty;
}
