namespace DoctorConnect.Infrastructure.Sms;

public class TwilioOptions
{
    public const string SectionName = "Twilio";

    public string AccountSid  { get; init; } = string.Empty;
    public string AuthToken   { get; init; } = string.Empty;
    public string FromNumber  { get; init; } = string.Empty;
    public bool   Enabled     { get; init; } = false;
}
