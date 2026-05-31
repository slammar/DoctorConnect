using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DoctorConnect.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DoctorConnect.Infrastructure.Email;

public class SendGridEmailService : IEmailService
{
    private readonly HttpClient _http;
    private readonly SendGridOptions _options;
    private readonly ILogger<SendGridEmailService> _logger;

    public SendGridEmailService(
        HttpClient http,
        IOptions<SendGridOptions> options,
        ILogger<SendGridEmailService> logger)
    {
        _http    = http;
        _options = options.Value;
        _logger  = logger;
    }

    public async Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            _logger.LogInformation(
                "[DEV] Email to {To}: {Subject} — SendGrid disabled, skipping send.",
                message.ToEmail, message.Subject);
            return;
        }

        var payload = new
        {
            personalizations = new[]
            {
                new { to = new[] { new { email = message.ToEmail, name = message.ToName } } }
            },
            from    = new { email = _options.FromEmail, name = _options.FromName },
            subject = message.Subject,
            content = new[]
            {
                new { type = "text/html", value = message.HtmlBody },
                new { type = "text/plain", value = message.PlainTextBody ?? StripHtml(message.HtmlBody) },
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.sendgrid.com/v3/mail/send");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        var response = await _http.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "SendGrid returned {StatusCode} for {To}: {Body}",
                (int)response.StatusCode, message.ToEmail, body);
            throw new HttpRequestException(
                $"SendGrid email delivery failed ({(int)response.StatusCode}).");
        }

        _logger.LogDebug("Email sent to {To} via SendGrid", message.ToEmail);
    }

    private static string StripHtml(string html)
    {
        return System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", string.Empty);
    }
}
