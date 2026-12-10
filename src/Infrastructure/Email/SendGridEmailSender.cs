using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Abstractions.Email;
using Application.Options;
using Microsoft.Extensions.Options;

namespace Infrastructure.Email;

public sealed class SendGridEmailSender(HttpClient httpClient, IOptions<EmailOptions> options) : IEmailSender
{
    public const string SendEndpoint = "https://api.sendgrid.com/v3/mail/send";

    public async Task SendAsync(
        string toEmail,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey) || string.IsNullOrWhiteSpace(settings.FromEmail))
        {
            throw new InvalidOperationException("SendGrid:ApiKey e Email:FromEmail são obrigatórios.");
        }

        using var request = CreateRequest(settings, toEmail, subject, body);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"SendGrid HTTP {(int)response.StatusCode}: {responseBody}");
        }
    }

    private static HttpRequestMessage CreateRequest(
        EmailOptions settings,
        string toEmail,
        string subject,
        string body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, SendEndpoint);
        try
        {
            request.Content = JsonContent.Create(new
            {
                personalizations = new[] { new { to = new[] { new { email = toEmail } } } },
                from = new { email = settings.FromEmail, name = settings.FromName },
                subject,
                content = new[] { new { type = "text/plain", value = body } }
            });
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            return request;
        }
        catch
        {
            request.Dispose();
            throw;
        }
    }
}
