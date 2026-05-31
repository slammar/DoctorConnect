namespace DoctorConnect.Application.Interfaces;

/// <summary>Result of an SMS send attempt.</summary>
public record SmsResult(bool IsSuccess, string? MessageSid = null, string? ErrorMessage = null);

/// <summary>
/// Sends outbound SMS messages. Implemented by TwilioSmsService in Infrastructure.
/// In tests, replace with a no-op stub.
/// </summary>
public interface ISmsService
{
    /// <summary>Single attempt. Never throws — failures are returned as SmsResult(false, ...).</summary>
    Task<SmsResult> SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default);

    /// <summary>Retries up to maxAttempts with exponential back-off. Never throws.</summary>
    Task<SmsResult> SendWithRetryAsync(string toPhoneNumber, string message, int maxAttempts = 3, CancellationToken cancellationToken = default);
}
