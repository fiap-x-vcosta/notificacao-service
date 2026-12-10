namespace Application.Options;

public sealed class UploadOptions
{
    public const string SectionName = "Upload";

    public string BaseUrl { get; set; } = string.Empty;
}
