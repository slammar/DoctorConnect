using DoctorConnect.Application.DTOs.Auth;

namespace DoctorConnect.Application.Interfaces;

public interface IAuthService
{
    /// <summary>Registers a new Doctor account and returns a token pair.</summary>
    Task<AuthResponse> RegisterDoctorAsync(RegisterDoctorRequest request, CancellationToken cancellationToken = default);

    /// <summary>Registers a new Patient account and returns a token pair.</summary>
    Task<AuthResponse> RegisterPatientAsync(RegisterPatientRequest request, CancellationToken cancellationToken = default);

    /// <summary>Kept for backward-compatibility. Prefer RegisterDoctorAsync / RegisterPatientAsync.</summary>
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    /// <summary>Authenticates with email + password and returns a token pair.</summary>
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>Issues a new token pair using a valid refresh token (rotates the refresh token).</summary>
    Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends a 6-digit OTP via SMS to the registered phone number.</summary>
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Verifies the OTP and sets a new password; invalidates all existing sessions.</summary>
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Revokes the user's refresh token (logout). The access token expires naturally.</summary>
    Task RevokeTokenAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a 6-digit OTP via SMS to the authenticated user's phone to verify their account.
    /// Enforces a 60-second cooldown between requests.
    /// </summary>
    Task SendPhoneVerificationAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies the OTP and marks the user's account as verified (<c>IsEmailVerified = true</c>).
    /// Returns a fresh token pair so the client immediately gets an updated JWT.
    /// </summary>
    Task<AuthResponse> VerifyPhoneAsync(Guid userId, VerifyPhoneRequest request, CancellationToken cancellationToken = default);

    /// <summary>Verifies the current password and sets a new one; invalidates all sessions.</summary>
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
