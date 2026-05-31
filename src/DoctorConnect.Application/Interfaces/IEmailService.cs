namespace DoctorConnect.Application.Interfaces;

public class EmailMessage
{
    public required string ToEmail     { get; init; }
    public string?         ToName      { get; init; }
    public required string Subject     { get; init; }
    public required string HtmlBody    { get; init; }
    public string?         PlainTextBody { get; init; }
}

public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
