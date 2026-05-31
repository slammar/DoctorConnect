using DoctorConnect.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Twilio;
using Twilio.Exceptions;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace DoctorConnect.Infrastructure.Sms;

public class TwilioSmsService : ISmsService
{
    private readonly TwilioOptions _options;
    private readonly ILogger<TwilioSmsService> _logger;

    // TwilioClient.Init is a one-time global call; guard it across scoped instances.
    private static bool _initialized;
    private static readonly object _initLock = new();

    public TwilioSmsService(IOptions<TwilioOptions> options, ILogger<TwilioSmsService> logger)
    {
        _options = options.Value;
        _logger  = logger;

        if (_options.Enabled && !string.IsNullOrWhiteSpace(_options.AccountSid))
        {
            lock (_initLock)
            {
                if (!_initialized)
                {
                    TwilioClient.Init(_options.AccountSid, _options.AuthToken);
                    _initialized = true;
                    _logger.LogInformation("Twilio client initialized (live mode).");
                }
            }
        }
        else
        {
            _logger.LogDebug("Twilio disabled — SMS will be logged only (dev mode).");
        }
    }

    public async Task<SmsResult> SendAsync(
        string toPhoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizePhone(toPhoneNumber);
        if (normalized is null)
        {
            _logger.LogWarning("SMS skipped — invalid phone number: {Raw}", toPhoneNumber);
            return new SmsResult(false, ErrorMessage: "Numéro de téléphone invalide.");
        }

        if (string.IsNullOrWhiteSpace(message))
            return new SmsResult(false, ErrorMessage: "Message vide.");

        // Dev / disabled mode — log and return a mock success
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.AccountSid))
        {
            _logger.LogInformation("[SMS DEV] To:{To} | {Message}", normalized, message);
            return new SmsResult(true, MessageSid: "dev-mock-sid");
        }

        if (string.IsNullOrWhiteSpace(_options.FromNumber))
        {
            _logger.LogError("Twilio FromNumber is not configured.");
            return new SmsResult(false, ErrorMessage: "Numéro expéditeur non configuré.");
        }

        try
        {
            var msg = await MessageResource.CreateAsync(
                to:   new PhoneNumber(normalized),
                from: new PhoneNumber(_options.FromNumber),
                body: message);

            _logger.LogInformation(
                "SMS sent — SID:{Sid} Status:{Status} To:{To}",
                msg.Sid, msg.Status, normalized);

            return new SmsResult(true, MessageSid: msg.Sid);
        }
        catch (ApiException ex)
        {
            _logger.LogError(ex,
                "Twilio API error (code {Code}) sending to {To}: {Msg}",
                ex.Code, normalized, ex.Message);
            return new SmsResult(false, ErrorMessage: $"Twilio error {ex.Code}: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error sending SMS to {To}.", normalized);
            return new SmsResult(false, ErrorMessage: ex.Message);
        }
    }

    public async Task<SmsResult> SendWithRetryAsync(
        string toPhoneNumber,
        string message,
        int maxAttempts = 3,
        CancellationToken cancellationToken = default)
    {
        SmsResult last = new(false, ErrorMessage: "No attempts made.");

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            last = await SendAsync(toPhoneNumber, message, cancellationToken);

            if (last.IsSuccess) return last;

            // Non-retryable failures
            if (last.ErrorMessage?.Contains("invalide") == true ||
                last.ErrorMessage?.Contains("vide")     == true)
                return last;

            if (attempt < maxAttempts)
            {
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                _logger.LogWarning(
                    "SMS attempt {Attempt}/{Max} failed — retrying in {Delay}s. Error: {Err}",
                    attempt, maxAttempts, delay.TotalSeconds, last.ErrorMessage);
                await Task.Delay(delay, cancellationToken);
            }
        }

        _logger.LogError(
            "SMS permanently failed after {Max} attempts to {To}.",
            maxAttempts, toPhoneNumber);
        return last;
    }

    // ── Phone normalisation ───────────────────────────────────────────────────

    private static string? NormalizePhone(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var clean = new string(raw.Where(c => char.IsDigit(c) || c == '+').ToArray());
        if (clean.Length == 0) return null;

        if (clean.StartsWith('+'))                           return clean;           // already E.164
        if (clean.Length == 8  && clean.All(char.IsDigit))  return "+216" + clean;  // local TN 8-digit
        if (clean.Length == 11 && clean.StartsWith("216"))  return "+"    + clean;  // 216XXXXXXXX
        if (clean.Length == 12 && clean.StartsWith("0216")) return "+"    + clean[1..]; // 0216XXXXXXXX

        return null;
    }
}
