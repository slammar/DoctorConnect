using System.Security.Cryptography;
using DoctorConnect.Application.DTOs.Auth;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

/// <summary>
/// Orchestrates authentication flows: register, login, token refresh,
/// SMS-based password reset, and logout.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUnitOfWork  _uow;
    private readonly IJwtService  _jwt;
    private readonly IPasswordHasher _hasher;
    private readonly ISmsService  _sms;
    private readonly ICacheService _cache;
    private readonly INotificationService _notification;
    private readonly ILogger<AuthService> _logger;

    // Cache key prefixes
    private const string OtpCachePrefix    = "auth:otp:";
    private const string OtpCooldownPrefix = "auth:otp_cooldown:";
    private const string OtpAttemptsPrefix = "auth:otp_attempts:";

    // Cache TTLs and limits
    private static readonly TimeSpan OtpExpiry   = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan OtpCooldown = TimeSpan.FromSeconds(60);
    private const int MaxOtpAttempts = 5;

    public AuthService(
        IUnitOfWork uow,
        IJwtService jwt,
        IPasswordHasher hasher,
        ISmsService sms,
        ICacheService cache,
        INotificationService notification,
        ILogger<AuthService> logger)
    {
        _uow          = uow;
        _jwt          = jwt;
        _hasher       = hasher;
        _sms          = sms;
        _cache        = cache;
        _notification = notification;
        _logger       = logger;
    }

    // ── Register Doctor ───────────────────────────────────────────────────────

    public async Task<AuthResponse> RegisterDoctorAsync(
        RegisterDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _uow.Users.IsEmailTakenAsync(email, cancellationToken))
            throw new ConflictException("Un compte avec cette adresse email existe déjà.");

        if (request.PhoneNumber is not null
            && await _uow.Users.IsPhoneTakenAsync(request.PhoneNumber.Trim(), cancellationToken))
            throw new ConflictException("Ce numéro de téléphone est déjà associé à un compte.");

        var licenseNumber = request.LicenseNumber.Trim();
        if (await _uow.Doctors.IsLicenseNumberTakenAsync(licenseNumber, cancellationToken))
            throw new ConflictException("Ce numéro de licence médicale est déjà enregistré.");

        // Verify specialty exists
        var specialty = await _uow.Specialties.GetByIdAsync(request.SpecialtyId, cancellationToken)
            ?? throw new BusinessRuleException($"La spécialité sélectionnée n'existe pas (id={request.SpecialtyId}).");

        User? user = null;
        string? refreshToken = null;

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            refreshToken = _jwt.GenerateRefreshToken();
            var issuedAt = DateTime.UtcNow;

            user = new User
            {
                Email                  = email,
                PasswordHash           = _hasher.Hash(request.Password),
                FirstName              = request.FirstName.Trim(),
                LastName               = request.LastName.Trim(),
                PhoneNumber            = request.PhoneNumber?.Trim(),
                Gender                 = request.Gender,
                Role                   = UserRole.Doctor,
                IsActive               = true,
                IsEmailVerified        = false,
                RefreshToken           = refreshToken,
                RefreshTokenExpiryTime = issuedAt.AddDays(_jwt.GetRefreshTokenExpiryDays()),
                RefreshTokenIssuedAt   = issuedAt,
            };

            await _uow.Users.AddAsync(user, ct);
            await _uow.SaveChangesAsync(ct); // flush to get user.Id

            await _uow.Doctors.AddAsync(new Doctor
            {
                UserId        = user.Id,
                SpecialtyId   = request.SpecialtyId,
                LicenseNumber = licenseNumber,
                ClinicName    = request.ClinicName.Trim(),
                City          = request.City.Trim(),
                Biography     = request.Biography?.Trim(),
                IsAvailable   = false,   // requires admin verification first
                IsVerified    = false,
            }, ct);

            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Doctor account registered: {UserId} ({Email}), License={License}, Specialty={Specialty}",
            user!.Id, user.Email, licenseNumber, specialty.NameFr);

        // Welcome SMS — fire and forget (don't block registration on SMS failure)
        if (user.PhoneNumber is not null)
            _ = SendWelcomeSmsAsync(user.PhoneNumber,
                $"Bienvenue Dr. {user.LastName} sur DoctorConnect ! " +
                $"Votre compte est en cours de vérification. Vous serez notifié(e) dès son activation.");

        // Notify admins of new pending doctor (awaited — fire-and-forget would race with scope disposal)
        try
        {
            await _notification.NotifyDoctorRegisteredAsync(user.FullName, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to notify admins of new doctor registration.");
        }

        return BuildResponse(user, _jwt.GenerateAccessToken(user), refreshToken!);
    }

    // ── Register Patient ──────────────────────────────────────────────────────

    public async Task<AuthResponse> RegisterPatientAsync(
        RegisterPatientRequest request,
        CancellationToken cancellationToken = default)
    {
        // Email uniqueness (when provided)
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = request.Email.Trim().ToLowerInvariant();
            if (await _uow.Users.IsEmailTakenAsync(email, cancellationToken))
                throw new ConflictException("Un compte avec cette adresse email existe déjà.");
        }

        // Phone uniqueness (always checked — phone is required for phone-only patients)
        var phone = request.PhoneNumber?.Trim();
        if (phone is not null && await _uow.Users.IsPhoneTakenAsync(phone, cancellationToken))
            throw new ConflictException("Ce numéro de téléphone est déjà associé à un compte.");

        User? user = null;
        string? refreshToken = null;

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            refreshToken = _jwt.GenerateRefreshToken();
            var issuedAt = DateTime.UtcNow;

            user = new User
            {
                Email                  = string.IsNullOrWhiteSpace(request.Email)
                                            ? null
                                            : request.Email.Trim().ToLowerInvariant(),
                PasswordHash           = _hasher.Hash(request.Password),
                FirstName              = request.FirstName.Trim(),
                LastName               = request.LastName.Trim(),
                PhoneNumber            = phone,
                Gender                 = request.Gender,
                DateOfBirth            = request.DateOfBirth,
                Role                   = UserRole.Patient,
                IsActive               = true,
                IsEmailVerified        = false,
                RefreshToken           = refreshToken,
                RefreshTokenExpiryTime = issuedAt.AddDays(_jwt.GetRefreshTokenExpiryDays()),
                RefreshTokenIssuedAt   = issuedAt,
            };

            await _uow.Users.AddAsync(user, ct);
            await _uow.SaveChangesAsync(ct);

            await _uow.Patients.AddAsync(new Patient { UserId = user.Id }, ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Patient account registered: {UserId}, Email={Email}, Phone={Phone}",
            user!.Id, user.Email ?? "(none)", phone ?? "(none)");

        // Welcome SMS — fire and forget
        if (phone is not null)
            _ = SendWelcomeSmsAsync(phone,
                $"Bienvenue {user.FirstName} sur DoctorConnect ! " +
                $"Prenez vos rendez-vous médicaux en quelques clics.");

        return BuildResponse(user, _jwt.GenerateAccessToken(user), refreshToken!);
    }

    // ── Register (legacy) ─────────────────────────────────────────────────────

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        // Only Patient and Doctor can self-register; Admin/Staff are created internally.
        if (request.Role is not (UserRole.Patient or UserRole.Doctor))
            throw new BusinessRuleException("Only Patient and Doctor accounts can be created via registration.");

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _uow.Users.IsEmailTakenAsync(email, cancellationToken))
            throw new ConflictException("An account with this email address already exists.");

        if (request.Role == UserRole.Doctor)
        {
            if (string.IsNullOrWhiteSpace(request.LicenseNumber))
                throw new BusinessRuleException("License number is required for doctor registration.");

            if (!request.SpecialtyId.HasValue || request.SpecialtyId.Value == Guid.Empty)
                throw new BusinessRuleException("A specialty must be selected for doctor registration.");

            if (await _uow.Doctors.IsLicenseNumberTakenAsync(request.LicenseNumber.Trim(), cancellationToken))
                throw new ConflictException("A doctor with this license number is already registered.");
        }

        User? user = null;
        string? refreshToken = null;

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            refreshToken = _jwt.GenerateRefreshToken();

            user = new User
            {
                Email                  = email,
                PasswordHash           = _hasher.Hash(request.Password),
                FirstName              = request.FirstName.Trim(),
                LastName               = request.LastName.Trim(),
                PhoneNumber            = request.PhoneNumber?.Trim(),
                Role                   = request.Role,
                Gender                 = request.Gender,
                IsActive               = true,
                IsEmailVerified        = false,
                RefreshToken           = refreshToken,
                RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(_jwt.GetRefreshTokenExpiryDays()),
            };

            await _uow.Users.AddAsync(user, ct);
            await _uow.SaveChangesAsync(ct);

            if (request.Role == UserRole.Doctor)
            {
                await _uow.Doctors.AddAsync(new Doctor
                {
                    UserId        = user.Id,
                    SpecialtyId   = request.SpecialtyId!.Value,
                    LicenseNumber = request.LicenseNumber!.Trim(),
                    IsAvailable   = false,
                    IsVerified    = false,
                }, ct);
            }
            else
            {
                await _uow.Patients.AddAsync(new Patient { UserId = user.Id }, ct);
            }

            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation("New {Role} account registered: {UserId} ({Email})",
            user!.Role, user.Id, user.Email);

        return BuildResponse(user, _jwt.GenerateAccessToken(user), refreshToken!);
    }

    // ── Login ─────────────────────────────────────────────────────────────────

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        // Generic message prevents user enumeration
        const string invalid = "Invalid email or password.";

        var user = await _uow.Users.GetByEmailOrPhoneAsync(
            request.Email.Trim(), cancellationToken)
            ?? throw new UnauthorizedException(invalid);

        if (!_hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException(invalid);

        if (!user.IsActive)
            throw new UnauthorizedException("Your account has been deactivated. Please contact support.");

        // Start a new session: rotate token + stamp the session origin time
        var refreshToken       = _jwt.GenerateRefreshToken();
        var now                = DateTime.UtcNow;
        user.RefreshToken           = refreshToken;
        user.RefreshTokenExpiryTime = now.AddDays(_jwt.GetRefreshTokenExpiryDays());
        user.RefreshTokenIssuedAt   = now;   // absolute expiry anchored here
        user.UpdatedBy              = user.Id.ToString();
        user.UpdatedAt              = now;

        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("User {UserId} logged in successfully", user.Id);

        return BuildResponse(user, _jwt.GenerateAccessToken(user), refreshToken);
    }

    // ── Refresh Token ─────────────────────────────────────────────────────────

    public async Task<AuthResponse> RefreshTokenAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine("========== REFRESH TOKEN RECEIVED ==========");
        Console.WriteLine(request.RefreshToken);
        var user = await _uow.Users.GetByRefreshTokenAsync(request.RefreshToken, cancellationToken)
            ?? throw new UnauthorizedException("Invalid or expired refresh token.");

        var now = DateTime.UtcNow;
        _logger.LogWarning("USER FOUND: {found}", user );
        if (user.RefreshTokenExpiryTime is null || user.RefreshTokenExpiryTime <= now)
            throw new UnauthorizedException("Refresh token has expired. Please sign in again.");

        if (!user.IsActive)
            throw new UnauthorizedException("Account is deactivated.");

        // Enforce absolute session ceiling — prevents indefinitely-live sessions
        // from refresh activity alone.
        if (user.RefreshTokenIssuedAt is not null)
        {
            var absoluteExpiry = user.RefreshTokenIssuedAt.Value
                .AddDays(_jwt.GetAbsoluteSessionExpiryDays());
            _logger.LogInformation(
                    "Absolute session expiry reached for user date : {datexpire}",
                    absoluteExpiry);
            if (now >= absoluteExpiry)
            {
                // Clean up the stale session before throwing
                user.RefreshToken           = null;
                user.RefreshTokenExpiryTime = null;
                user.RefreshTokenIssuedAt   = null;
                user.UpdatedBy              = user.Id.ToString();
                user.UpdatedAt              = now;
                _uow.Users.Update(user);
                await _uow.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Absolute session expiry reached for user {UserId}; forced logout",
                    user.Id);

                throw new UnauthorizedException(
                    "Your session has expired after the maximum allowed period. Please sign in again.");
            }
        }

        // Rotate: never reuse a refresh token; preserve the original IssuedAt
        var newRefreshToken = _jwt.GenerateRefreshToken();
        user.RefreshToken           = newRefreshToken;
        user.RefreshTokenExpiryTime = now.AddDays(_jwt.GetRefreshTokenExpiryDays());
        // RefreshTokenIssuedAt intentionally NOT updated — it anchors absolute expiry
        user.UpdatedBy              = user.Id.ToString();
        user.UpdatedAt              = now;

        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        return BuildResponse(user, _jwt.GenerateAccessToken(user), newRefreshToken);
    }

    // ── Forgot Password (OTP via SMS) ─────────────────────────────────────────

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var phone       = request.PhoneNumber.Trim();
        var cooldownKey = $"{OtpCooldownPrefix}{phone}";

        // Enforce 60-second cooldown between OTP requests per phone.
        // Prevents SMS-cost abuse; always returns 200 so we never leak registration status.
        var onCooldown = await _cache.GetAsync<bool>(cooldownKey, cancellationToken);
        if (onCooldown)
        {
            _logger.LogDebug("OTP request throttled for {Phone} (cooldown active)", phone);
            return;
        }

        // Always return 200 — never reveal whether a phone number is registered
        var user = await _uow.Users.FirstOrDefaultAsync(
            u => u.PhoneNumber == phone, cancellationToken);

        if (user is null || !user.IsActive)
        {
            _logger.LogWarning("Forgot-password for unknown/inactive phone: {Phone}", phone);
            return; // silent success
        }

        var otp      = GenerateOtp();
        var cacheKey = $"{OtpCachePrefix}{phone}";

        // Store OTP in cache, then arm the cooldown
        await _cache.SetAsync(cacheKey, otp, OtpExpiry, cancellationToken);
        await _cache.SetAsync(cooldownKey, true, OtpCooldown, cancellationToken);

        // Also persist in DB so the OTP survives cache eviction / API restarts
        user.PhoneVerificationCode   = otp;
        user.PhoneVerificationExpiry = DateTime.UtcNow.Add(OtpExpiry);
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        var message = $"[DoctorConnect] Votre code de vérification : {otp}. " +
                      $"Valable 30 minutes. Ne le partagez jamais.";
        var smsResult = await _sms.SendAsync(phone, message, cancellationToken);
        if (smsResult.IsSuccess)
            _logger.LogInformation("OTP SMS dispatched to {Phone} for user {UserId}", phone, user.Id);
        else
            _logger.LogError("SMS delivery failed for {Phone}: {Error}. OTP stored in cache and DB.", phone, smsResult.ErrorMessage);
    }

    // ── Reset Password ────────────────────────────────────────────────────────

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var phone       = request.PhoneNumber.Trim();
        var otpKey      = $"{OtpCachePrefix}{phone}";
        var attemptsKey = $"{OtpAttemptsPrefix}{phone}";

        var storedOtp = await _cache.GetAsync<string>(otpKey, cancellationToken);

        // DB fallback: cache is cleared on API restart — check persisted OTP
        if (storedOtp is null)
        {
            var tempUser = await _uow.Users.FirstOrDefaultAsync(
                u => u.PhoneNumber == phone, cancellationToken);
            if (tempUser?.PhoneVerificationCode is not null
                && tempUser.PhoneVerificationExpiry.HasValue
                && tempUser.PhoneVerificationExpiry.Value > DateTime.UtcNow)
                storedOtp = tempUser.PhoneVerificationCode;
        }

        if (storedOtp is null)
            throw new BusinessRuleException("Code invalide ou expiré. Veuillez demander un nouveau code.");

        // Brute-force protection: lock after MaxOtpAttempts wrong guesses.
        // A 6-digit OTP has 900,000 combinations — unlimited attempts would allow
        // exhaustive search within the 10-minute window.
        var attempts = await _cache.GetAsync<int>(attemptsKey, cancellationToken);
        if (attempts >= MaxOtpAttempts)
        {
            // Invalidate the OTP so the attacker must request a new one (restarting the window)
            await _cache.RemoveAsync(otpKey, cancellationToken);
            await _cache.RemoveAsync(attemptsKey, cancellationToken);
            _logger.LogWarning("OTP brute-force lockout for {Phone} after {Max} attempts", phone, MaxOtpAttempts);
            throw new BusinessRuleException("Trop de tentatives incorrectes. Veuillez demander un nouveau code.");
        }

        if (storedOtp != request.Otp)
        {
            var newAttempts = attempts + 1;
            await _cache.SetAsync(attemptsKey, newAttempts, OtpExpiry, cancellationToken);

            _logger.LogWarning(
                "OTP mismatch for {Phone}: attempt {Attempt}/{Max}",
                phone, newAttempts, MaxOtpAttempts);

            // Once the last attempt is consumed, pre-emptively kill the OTP
            if (newAttempts >= MaxOtpAttempts)
            {
                await _cache.RemoveAsync(otpKey, cancellationToken);
                await _cache.RemoveAsync(attemptsKey, cancellationToken);
                throw new BusinessRuleException("Trop de tentatives incorrectes. Veuillez demander un nouveau code.");
            }

            throw new BusinessRuleException("Code incorrect. Veuillez réessayer.");
        }

        var user = await _uow.Users.FirstOrDefaultAsync(
            u => u.PhoneNumber == phone, cancellationToken)
            ?? throw new NotFoundException("User", phone);

        // Update password and invalidate all existing sessions
        var now = DateTime.UtcNow;
        user.PasswordHash            = _hasher.Hash(request.NewPassword);
        user.RefreshToken            = null;
        user.RefreshTokenExpiryTime  = null;
        user.RefreshTokenIssuedAt    = null;
        user.PhoneVerificationCode   = null;
        user.PhoneVerificationExpiry = null;
        user.UpdatedBy               = user.Id.ToString();
        user.UpdatedAt               = now;

        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        // Consume OTP and clear the attempts counter (one-time use)
        await _cache.RemoveAsync(otpKey, cancellationToken);
        await _cache.RemoveAsync(attemptsKey, cancellationToken);

        _logger.LogInformation("Password reset successfully for user {UserId} ({Phone})", user.Id, phone);
    }

    // ── Send Phone Verification OTP ───────────────────────────────────────────

    public async Task SendPhoneVerificationAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (user.IsEmailVerified)
            throw new BusinessRuleException("Ce compte est déjà vérifié.");

        if (user.PhoneNumber is null)
            throw new BusinessRuleException("Aucun numéro de téléphone associé à ce compte. La vérification par SMS n'est pas possible.");

        var phone       = user.PhoneNumber;
        var cooldownKey = $"{OtpCooldownPrefix}verify:{phone}";

        var onCooldown = await _cache.GetAsync<bool>(cooldownKey, cancellationToken);
        if (onCooldown)
        {
            _logger.LogDebug("Verification OTP request throttled for user {UserId} (cooldown active)", userId);
            return; // silent — don't leak timing info
        }

        var otp      = GenerateOtp();
        var cacheKey = $"{OtpCachePrefix}verify:{phone}";
        var expiry   = DateTime.UtcNow.Add(OtpExpiry);

        // Primary: cache (fast); secondary: DB (survives cache eviction / restarts)
        await _cache.SetAsync(cacheKey, otp, OtpExpiry, cancellationToken);
        await _cache.SetAsync(cooldownKey, true, OtpCooldown, cancellationToken);

        user.PhoneVerificationCode   = otp;
        user.PhoneVerificationExpiry = expiry;
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        var message = $"[DoctorConnect] Votre code de vérification : {otp}. " +
                      $"Valable 30 minutes. Ne le partagez jamais.";
        var smsResult = await _sms.SendAsync(phone, message, cancellationToken);
        if (smsResult.IsSuccess)
            _logger.LogInformation("Verification OTP dispatched to user {UserId} ({Phone})", userId, phone);
        else
            _logger.LogError("Verification SMS failed for user {UserId}: {Error}. OTP still stored.", userId, smsResult.ErrorMessage);
    }

    // ── Verify Phone ──────────────────────────────────────────────────────────

    public async Task<AuthResponse> VerifyPhoneAsync(
        Guid userId,
        VerifyPhoneRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (user.IsEmailVerified)
            throw new BusinessRuleException("Ce compte est déjà vérifié.");

        if (user.PhoneNumber is null)
            throw new BusinessRuleException("Aucun numéro de téléphone associé à ce compte.");

        var phone       = user.PhoneNumber;
        var otpKey      = $"{OtpCachePrefix}verify:{phone}";
        var attemptsKey = $"{OtpAttemptsPrefix}verify:{phone}";

        // Cache is the fast path; DB is the reliable fallback (survives restarts/eviction)
        var storedOtp = await _cache.GetAsync<string>(otpKey, cancellationToken);
        if (storedOtp is null && user.PhoneVerificationCode is not null)
        {
            if (user.PhoneVerificationExpiry.HasValue && user.PhoneVerificationExpiry.Value > DateTime.UtcNow)
                storedOtp = user.PhoneVerificationCode;
        }

        if (storedOtp is null)
            throw new BusinessRuleException("Code invalide ou expiré. Veuillez demander un nouveau code.");

        var attempts = await _cache.GetAsync<int>(attemptsKey, cancellationToken);
        if (attempts >= MaxOtpAttempts)
        {
            await _cache.RemoveAsync(otpKey, cancellationToken);
            await _cache.RemoveAsync(attemptsKey, cancellationToken);
            _logger.LogWarning("Verification OTP brute-force lockout for user {UserId}", userId);
            throw new BusinessRuleException("Trop de tentatives incorrectes. Veuillez demander un nouveau code.");
        }

        if (storedOtp != request.Otp)
        {
            var newAttempts = attempts + 1;
            await _cache.SetAsync(attemptsKey, newAttempts, OtpExpiry, cancellationToken);

            if (newAttempts >= MaxOtpAttempts)
            {
                await _cache.RemoveAsync(otpKey, cancellationToken);
                await _cache.RemoveAsync(attemptsKey, cancellationToken);
                throw new BusinessRuleException("Trop de tentatives incorrectes. Veuillez demander un nouveau code.");
            }

            throw new BusinessRuleException("Code incorrect. Veuillez réessayer.");
        }

        // OTP correct — mark account as verified and issue fresh tokens
        var now          = DateTime.UtcNow;
        var refreshToken = _jwt.GenerateRefreshToken();

        user.IsEmailVerified          = true;
        user.PhoneVerificationCode    = null;
        user.PhoneVerificationExpiry  = null;
        user.RefreshToken             = refreshToken;
        user.RefreshTokenExpiryTime   = now.AddDays(_jwt.GetRefreshTokenExpiryDays());
        user.RefreshTokenIssuedAt     = now;
        user.UpdatedBy                = userId.ToString();
        user.UpdatedAt                = now;

        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        // Consume OTP
        await _cache.RemoveAsync(otpKey, cancellationToken);
        await _cache.RemoveAsync(attemptsKey, cancellationToken);

        _logger.LogInformation("User {UserId} ({Phone}) verified their account successfully", userId, phone);

        return BuildResponse(user, _jwt.GenerateAccessToken(user), refreshToken);
    }

    // ── Revoke Token (Logout) ─────────────────────────────────────────────────

    public async Task RevokeTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken);
        if (user is null) return;

        user.RefreshToken           = null;
        user.RefreshTokenExpiryTime = null;
        user.UpdatedBy              = userId.ToString();
        user.UpdatedAt              = DateTime.UtcNow;

        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("User {UserId} logged out (refresh token revoked)", userId);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (!_hasher.Verify(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedException("Current password is incorrect.");

        user.PasswordHash           = _hasher.Hash(request.NewPassword);
        user.RefreshToken           = null;
        user.RefreshTokenExpiryTime = null;
        user.UpdatedAt              = DateTime.UtcNow;

        _uow.Users.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("User {UserId} changed their password", userId);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private AuthResponse BuildResponse(User user, string accessToken, string refreshToken) => new()
    {
        AccessToken          = accessToken,
        RefreshToken         = refreshToken,
        AccessTokenExpiresAt = _jwt.GetAccessTokenExpiry(),
        User = new AuthUserDto
        {
            Id                = user.Id,
            Email             = user.Email ?? string.Empty,
            FullName          = user.FullName,
            Role              = user.Role.ToString(),
            PhoneNumber       = user.PhoneNumber,
            ProfilePictureUrl = user.ProfilePictureUrl,
        }
    };

    /// <summary>Fire-and-forget SMS — never blocks registration on SMS failure.</summary>
    private async Task SendWelcomeSmsAsync(string phone, string message)
    {
        var result = await _sms.SendAsync(phone, message);
        if (!result.IsSuccess)
            _logger.LogWarning("Welcome SMS failed for {Phone}: {Error}", phone, result.ErrorMessage);
    }

    /// <summary>Generates a cryptographically random 6-digit OTP.</summary>
    private static string GenerateOtp()
        => RandomNumberGenerator.GetInt32(100_000, 999_999).ToString();
}
