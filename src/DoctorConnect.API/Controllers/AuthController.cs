using System.Security.Claims;
using DoctorConnect.Application.DTOs.Auth;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoctorConnect.API.Controllers;

/// <summary>
/// Handles registration, login, token refresh, password reset via OTP, and logout.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Tags("Auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    // ── POST /api/v1/auth/register/doctor ────────────────────────────────────

    /// <summary>Register a new Doctor account.</summary>
    /// <remarks>
    /// Creates a Doctor account with <c>IsVerified = false</c> and <c>IsAvailable = false</c>.
    /// An admin must verify the account before the doctor appears in search results.
    ///
    /// Required: Email (unique), LicenseNumber (unique), SpecialtyId, ClinicName, City, Password.
    /// Optional: PhoneNumber (Tunisian format +216XXXXXXXX), Biography.
    /// </remarks>
    [HttpPost("register/doctor")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RegisterDoctor(
        [FromBody] RegisterDoctorRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _auth.RegisterDoctorAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AuthResponse>.Ok(result));
    }

    // ── POST /api/v1/auth/register/patient ───────────────────────────────────

    /// <summary>Register a new Patient account.</summary>
    /// <remarks>
    /// At least one of <c>Email</c> or <c>PhoneNumber</c> must be provided.
    /// Patients may register with phone number only (no email required).
    ///
    /// PhoneNumber must be Tunisian format: +216XXXXXXXX.
    /// </remarks>
    [HttpPost("register/patient")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RegisterPatient(
        [FromBody] RegisterPatientRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _auth.RegisterPatientAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AuthResponse>.Ok(result));
    }

    // ── POST /api/v1/auth/register (legacy) ──────────────────────────────────

    /// <summary>Register a new Patient or Doctor account (legacy endpoint).</summary>
    /// <remarks>Prefer <c>POST /register/doctor</c> or <c>POST /register/patient</c>.</remarks>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _auth.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AuthResponse>.Ok(result));
    }

    // ── POST /api/v1/auth/login ───────────────────────────────────────────────

    /// <summary>Authenticate with email and password; returns an access + refresh token pair.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _auth.LoginAsync(request, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result));
    }

    // ── POST /api/v1/auth/refresh-token ──────────────────────────────────────

    /// <summary>Issue a new token pair using a valid refresh token (rotates the refresh token).</summary>
    [HttpPost("refresh-token")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _auth.RefreshTokenAsync(request, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result));
    }

    // ── POST /api/v1/auth/forgot-password ────────────────────────────────────

    /// <summary>Send a 6-digit OTP via SMS to the registered phone number.</summary>
    /// <remarks>
    /// Always returns 200 — the response never reveals whether the phone number is registered.
    /// </remarks>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _auth.ForgotPasswordAsync(request, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "If an account with this number exists, an OTP has been sent."));
    }

    // ── POST /api/v1/auth/reset-password ─────────────────────────────────────

    /// <summary>Verify the OTP and set a new password; invalidates all existing sessions.</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _auth.ResetPasswordAsync(request, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Password reset successfully. Please log in with your new password."));
    }

    // ── POST /api/v1/auth/send-verification ──────────────────────────────────

    /// <summary>Send a verification OTP to the authenticated user's phone number.</summary>
    /// <remarks>
    /// Sends a 6-digit OTP via SMS to the user's registered phone number.
    /// Always returns 200 — enforces a 60-second cooldown silently.
    /// Requires the user to be authenticated.
    /// </remarks>
    [HttpPost("send-verification")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SendVerification(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(ApiResponse<object>.Fail("Invalid token."));

        await _auth.SendPhoneVerificationAsync(userId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Si un numéro de téléphone est associé à votre compte, un code de vérification a été envoyé."));
    }

    // ── POST /api/v1/auth/verify-phone ────────────────────────────────────────

    /// <summary>Verify the account using the OTP received by SMS.</summary>
    /// <remarks>
    /// Validates the 6-digit OTP and marks the account as verified.
    /// Returns a **fresh token pair** — the client must replace the stored tokens immediately.
    ///
    /// **Sample request:**
    /// ```json
    /// { "otp": "482917" }
    /// ```
    /// </remarks>
    [HttpPost("verify-phone")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> VerifyPhone(
        [FromBody] VerifyPhoneRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userIdClaim = User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(ApiResponse<object>.Fail("Invalid token."));

        var result = await _auth.VerifyPhoneAsync(userId, request, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Compte vérifié avec succès."));
    }

    // ── POST /api/v1/auth/change-password ────────────────────────────────────

    /// <summary>Change password for the authenticated user.</summary>
    /// <remarks>Invalidates all active sessions after a successful change.</remarks>
    [HttpPost("change-password")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userIdClaim = User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(ApiResponse<object>.Fail("Invalid token."));

        await _auth.ChangePasswordAsync(userId, request, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Password changed successfully. Please log in again."));
    }

    // ── GET /api/v1/auth/verify-email ─────────────────────────────────────────

    /// <summary>Verify email address via token.</summary>
    /// <remarks>
    /// This platform uses phone (SMS OTP) verification — use <c>POST /send-verification</c>
    /// and <c>POST /verify-phone</c> for the full verification flow.
    /// This endpoint accepts a <c>?token=</c> query parameter for email-link compatibility.
    /// </remarks>
    [HttpGet("verify-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public IActionResult VerifyEmail([FromQuery] string? token)
    {
        // Email-link verification is handled via SMS OTP in this platform.
        // Frontend should redirect users to the phone-verification flow.
        return Ok(ApiResponse<object?>.Ok(null,
            "Please use the SMS verification flow: POST /send-verification then POST /verify-phone."));
    }

    // ── POST /api/v1/auth/logout ──────────────────────────────────────────────

    /// <summary>Revoke the current user's refresh token (logout).</summary>
    /// <remarks>The access token expires naturally; clients should discard it immediately.</remarks>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(ApiResponse<object>.Fail("Invalid token."));

        await _auth.RevokeTokenAsync(userId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Logged out successfully."));
    }
}
