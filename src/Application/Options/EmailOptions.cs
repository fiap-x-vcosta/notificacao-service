namespace Application.Options;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public const string ApiKeySectionName = "SendGrid";

    public bool UseStub { get; set; }

    public string ApiKey { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "FIAP X";
}
