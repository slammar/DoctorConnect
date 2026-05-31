using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace DoctorConnect.IntegrationTests.Fixtures;

/// <summary>
/// Generates signed JWT tokens for integration test HTTP clients.
/// Uses the same signing key as the application under test.
/// </summary>
public static class JwtTestHelper
{
    public static string GenerateToken(
        Guid userId,
        string role,
        IServiceProvider services)
        => GenerateTokenCore(userId, role, services, notBefore: DateTime.UtcNow, expires: DateTime.UtcNow.AddHours(1));

    /// <summary>Generates a JWT that is already expired (nbf and exp in the past).</summary>
    public static string GenerateExpiredToken(
        Guid userId,
        string role,
        IServiceProvider services)
        => GenerateTokenCore(userId, role, services,
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires:   DateTime.UtcNow.AddHours(-1));

    private static string GenerateTokenCore(
        Guid userId, string role, IServiceProvider services,
        DateTime notBefore, DateTime expires)
    {
        var config   = services.GetRequiredService<IConfiguration>();
        var secret   = config["JwtSettings:SecretKey"]
            ?? throw new InvalidOperationException("JwtSettings:SecretKey not configured.");
        var issuer   = config["JwtSettings:Issuer"]   ?? "DoctorConnect";
        var audience = config["JwtSettings:Audience"] ?? "DoctorConnectUsers";

        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Use the exact short JWT claim names that the app reads.
        // MapInboundClaims = false means claims are stored as-is from the JWT payload,
        // so the app sees "sub" and "role" — not the long ClaimTypes URN strings.
        var claims = new[]
        {
            new Claim("sub",  userId.ToString()),
            new Claim("role", role),
        };

        // Disable default OutboundClaimTypeMap so claim names are written verbatim.
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        handler.OutboundClaimTypeMap.Clear();

        var token = new JwtSecurityToken(
            issuer:             issuer,
            audience:           audience,
            claims:             claims,
            notBefore:          notBefore,
            expires:            expires,
            signingCredentials: creds);

        return handler.WriteToken(token);
    }
}
