namespace DoctorConnect.API.Auth;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey               { get; init; } = string.Empty;
    public string Issuer                  { get; init; } = string.Empty;
    public string Audience                { get; init; } = string.Empty;
    public int    AccessTokenExpiryMinutes  { get; init; } = 15;
    public int    RefreshTokenExpiryDays    { get; init; } = 7;

    /// <summary>
    /// Hard ceiling on session lifetime regardless of refresh activity.
    /// After this many days from first login the refresh token is refused
    /// and the user must authenticate again from scratch.
    /// Default: 30 days.
    /// </summary>
    public int    AbsoluteSessionExpiryDays { get; init; } = 30;
}
