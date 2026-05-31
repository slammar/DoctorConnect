using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DoctorConnect.API.Auth;

/// <summary>
/// Generates and validates JWT access tokens; issues opaque refresh tokens.
/// </summary>
public class JwtService : IJwtService
{
    private readonly JwtSettings _settings;

    public JwtService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public string GenerateAccessToken(User user)
    {
        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub,        user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email,      user.Email ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.GivenName,  user.FirstName),   // → payload.given_name
            new Claim(JwtRegisteredClaimNames.FamilyName, user.LastName),    // → payload.family_name
            new Claim(JwtRegisteredClaimNames.Jti,        Guid.NewGuid().ToString()),
            new Claim("role",                             user.Role.ToString()),
            new Claim("is_active",                        user.IsActive.ToString()),        // → payload.is_active
            new Claim("is_email_verified",                user.IsEmailVerified.ToString()), // → payload.is_email_verified
        };

        var expiry = DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer:             _settings.Issuer,
            audience:           _settings.Audience,
            claims:             claims,
            notBefore:          DateTime.UtcNow,
            expires:            expiry,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    public ClaimsPrincipal? GetPrincipalFromExpiredToken(string accessToken)
    {
        var validationParams = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidIssuer              = _settings.Issuer,
            ValidateAudience         = true,
            ValidAudience            = _settings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(_settings.SecretKey)),
            ValidateLifetime         = false, // allow expired tokens for refresh
        };

        try
        {
            return new JwtSecurityTokenHandler()
                .ValidateToken(accessToken, validationParams, out _);
        }
        catch
        {
            return null;
        }
    }

    public DateTime GetAccessTokenExpiry()
        => DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes);

    public int GetRefreshTokenExpiryDays()
        => _settings.RefreshTokenExpiryDays;

    public int GetAbsoluteSessionExpiryDays()
        => _settings.AbsoluteSessionExpiryDays;
}
