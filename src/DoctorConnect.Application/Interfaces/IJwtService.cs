using System.Security.Claims;
using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Application.Interfaces;

public interface IJwtService
{
    /// <summary>Generates a signed JWT access token for the given user.</summary>
    string GenerateAccessToken(User user);

    /// <summary>Generates a cryptographically random, opaque refresh token.</summary>
    string GenerateRefreshToken();

    /// <summary>
    /// Validates a (potentially expired) access token and returns its claims principal.
    /// Returns null if the token is structurally invalid or signed with the wrong key.
    /// </summary>
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string accessToken);

    /// <summary>Returns the absolute UTC expiry time for a freshly issued access token.</summary>
    DateTime GetAccessTokenExpiry();

    /// <summary>Returns configured refresh token lifetime in days (sliding window).</summary>
    int GetRefreshTokenExpiryDays();

    /// <summary>Returns the hard ceiling on session lifetime in days (absolute, from first login).</summary>
    int GetAbsoluteSessionExpiryDays();
}
