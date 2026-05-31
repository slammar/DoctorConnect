namespace DoctorConnect.Infrastructure.Email;

public class SendGridOptions
{
    public const string SectionName = "SendGrid";

    public string ApiKey      { get; init; } = string.Empty;
    public string FromEmail   { get; init; } = "noreply@doctorconnect.tn";
    public string FromName    { get; init; } = "DoctorConnect";
    public bool   Enabled     { get; init; } = false;
}
