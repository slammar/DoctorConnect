using DoctorConnect.Application.DTOs.Auth;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Application.Services;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace DoctorConnect.UnitTests.Services;

/// <summary>
/// Unit tests for <see cref="AuthService"/>.
/// All dependencies are mocked — no database, cache, or SMS calls.
/// </summary>
public class AuthServiceTests
{
    // ── Mocks ─────────────────────────────────────────────────────────────────

    private readonly Mock<IUnitOfWork>           _uow     = new(MockBehavior.Strict);
    private readonly Mock<IJwtService>           _jwt     = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher>       _hasher  = new(MockBehavior.Strict);
    private readonly Mock<ISmsService>           _sms     = new();          // loose — fire-and-forget
    private readonly Mock<ICacheService>         _cache   = new();
    private readonly Mock<INotificationService>  _notif   = new();          // loose — fire-and-forget
    private readonly Mock<IUserRepository>       _users   = new(MockBehavior.Strict);
    private readonly Mock<IDoctorRepository>     _doctors = new(MockBehavior.Strict);
    private readonly Mock<IPatientRepository>    _patients    = new(MockBehavior.Strict);
    private readonly Mock<ISpecialtyRepository>  _specialties = new(MockBehavior.Strict);

    private AuthService CreateSut()
    {
        _uow.Setup(u => u.Users).Returns(_users.Object);
        _uow.Setup(u => u.Doctors).Returns(_doctors.Object);
        _uow.Setup(u => u.Patients).Returns(_patients.Object);
        _uow.Setup(u => u.Specialties).Returns(_specialties.Object);

        return new AuthService(
            _uow.Object,
            _jwt.Object,
            _hasher.Object,
            _sms.Object,
            _cache.Object,
            _notif.Object,
            NullLogger<AuthService>.Instance);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static readonly Guid _specialtyId = Guid.NewGuid();

    private static RegisterDoctorRequest ValidDoctorRequest() => new()
    {
        FirstName     = "Mehdi",
        LastName      = "Trabelsi",
        Email         = "mehdi@clinique.tn",
        Password      = "Str0ngP@ss!",
        ConfirmPassword = "Str0ngP@ss!",
        PhoneNumber   = "+21692123456",
        Gender        = Gender.Male,
        LicenseNumber = "LIC-001",
        SpecialtyId   = _specialtyId,
        ClinicName    = "Clinique Carthage",
        City          = "Tunis",
    };

    private static RegisterPatientRequest ValidPatientRequest() => new()
    {
        FirstName     = "Amine",
        LastName      = "Ben Salah",
        Email         = "amine@patient.tn",
        PhoneNumber   = "+21655987654",
        Password      = "Str0ngP@ss!",
        ConfirmPassword = "Str0ngP@ss!",
        Gender        = Gender.Male,
        DateOfBirth   = new DateTime(1990, 5, 15),
    };

    private static Specialty BuildSpecialty() => new()
    {
        Id     = _specialtyId,
        NameFr = "Cardiologie",
        NameAr = "أمراض القلب",
    };

    /// <summary>
    /// Sets up the JWT mock to return predictable tokens and standard expiry values.
    /// </summary>
    private void SetupJwt()
    {
        _jwt.Setup(j => j.GenerateRefreshToken()).Returns("refresh-token-abc");
        _jwt.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("access-token-xyz");
        _jwt.Setup(j => j.GetRefreshTokenExpiryDays()).Returns(7);
        _jwt.Setup(j => j.GetAccessTokenExpiry()).Returns(DateTime.UtcNow.AddHours(1));
    }

    /// <summary>
    /// Sets up <see cref="IUnitOfWork.ExecuteInTransactionAsync"/> to run the delegate immediately
    /// (simulating a committed transaction without actual DB involvement).
    /// </summary>
    private void SetupTransaction()
    {
        _uow.Setup(u => u.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>(
                async (op, ct) => await op(ct));

        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    // =========================================================================
    // RegisterDoctorAsync
    // =========================================================================

    [Fact]
    public async Task RegisterDoctorAsync_Success_ReturnsTokenPair()
    {
        // Arrange
        var request = ValidDoctorRequest();
        SetupJwt();
        SetupTransaction();

        _hasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _users.Setup(u => u.IsEmailTakenAsync(request.Email.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(false);
        _doctors.Setup(d => d.IsLicenseNumberTakenAsync(request.LicenseNumber, default)).ReturnsAsync(false);
        _specialties.Setup(s => s.GetByIdAsync(_specialtyId, default)).ReturnsAsync(BuildSpecialty());
        _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);
        _doctors.Setup(d => d.AddAsync(It.IsAny<Doctor>(), It.IsAny<CancellationToken>())).ReturnsAsync((Doctor d, CancellationToken _) => d);
        _sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SmsResult(true));

        var sut = CreateSut();

        // Act
        var result = await sut.RegisterDoctorAsync(request);

        // Assert
        result.AccessToken.Should().Be("access-token-xyz");
        result.RefreshToken.Should().Be("refresh-token-abc");
        result.User.Role.Should().Be(UserRole.Doctor.ToString());
        result.User.Email.Should().Be(request.Email.ToLower());
    }

    [Fact]
    public async Task RegisterDoctorAsync_DuplicateEmail_ThrowsConflict()
    {
        // Arrange
        var request = ValidDoctorRequest();
        _users.Setup(u => u.IsEmailTakenAsync(request.Email.ToLower(), default)).ReturnsAsync(true);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RegisterDoctorAsync(request))
            .Should().ThrowAsync<ConflictException>()
            .WithMessage("*email*");
    }

    [Fact]
    public async Task RegisterDoctorAsync_DuplicatePhone_ThrowsConflict()
    {
        // Arrange
        var request = ValidDoctorRequest();
        _users.Setup(u => u.IsEmailTakenAsync(request.Email.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(true);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RegisterDoctorAsync(request))
            .Should().ThrowAsync<ConflictException>()
            .WithMessage("*téléphone*");
    }

    [Fact]
    public async Task RegisterDoctorAsync_DuplicateLicense_ThrowsConflict()
    {
        // Arrange
        var request = ValidDoctorRequest();
        _users.Setup(u => u.IsEmailTakenAsync(request.Email.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(false);
        _doctors.Setup(d => d.IsLicenseNumberTakenAsync(request.LicenseNumber, default)).ReturnsAsync(true);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RegisterDoctorAsync(request))
            .Should().ThrowAsync<ConflictException>()
            .WithMessage("*licence*");
    }

    [Fact]
    public async Task RegisterDoctorAsync_InvalidSpecialty_ThrowsBusinessRule()
    {
        // Arrange
        var request = ValidDoctorRequest();
        _users.Setup(u => u.IsEmailTakenAsync(request.Email.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(false);
        _doctors.Setup(d => d.IsLicenseNumberTakenAsync(request.LicenseNumber, default)).ReturnsAsync(false);
        _specialties.Setup(s => s.GetByIdAsync(_specialtyId, default)).ReturnsAsync((Specialty?)null);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RegisterDoctorAsync(request))
            .Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*spécialité*");
    }

    [Fact]
    public async Task RegisterDoctorAsync_SmsFailure_DoesNotPropagateException()
    {
        // Arrange
        var request = ValidDoctorRequest();
        SetupJwt();
        SetupTransaction();

        _hasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _users.Setup(u => u.IsEmailTakenAsync(request.Email.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(false);
        _doctors.Setup(d => d.IsLicenseNumberTakenAsync(request.LicenseNumber, default)).ReturnsAsync(false);
        _specialties.Setup(s => s.GetByIdAsync(_specialtyId, default)).ReturnsAsync(BuildSpecialty());
        _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);
        _doctors.Setup(d => d.AddAsync(It.IsAny<Doctor>(), It.IsAny<CancellationToken>())).ReturnsAsync((Doctor d, CancellationToken _) => d);

        // SMS throws — registration must still succeed
        _sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Twilio down"));

        var sut = CreateSut();

        // Act & Assert — should complete without throwing
        var act = () => sut.RegisterDoctorAsync(request);
        await act.Should().NotThrowAsync();
    }

    // =========================================================================
    // RegisterPatientAsync
    // =========================================================================

    [Fact]
    public async Task RegisterPatientAsync_WithEmailAndPhone_ReturnsTokenPair()
    {
        // Arrange
        var request = ValidPatientRequest();
        SetupJwt();
        SetupTransaction();

        _hasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _users.Setup(u => u.IsEmailTakenAsync(request.Email!.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(false);
        _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);
        _patients.Setup(p => p.AddAsync(It.IsAny<Patient>(), It.IsAny<CancellationToken>())).ReturnsAsync((Patient p, CancellationToken _) => p);
        _sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SmsResult(true));

        var sut = CreateSut();

        // Act
        var result = await sut.RegisterPatientAsync(request);

        // Assert
        result.AccessToken.Should().Be("access-token-xyz");
        result.User.Role.Should().Be(UserRole.Patient.ToString());
    }

    [Fact]
    public async Task RegisterPatientAsync_PhoneOnly_NoEmailCheck_ReturnsTokenPair()
    {
        // Arrange — phone only (no email)
        var request = new RegisterPatientRequest
        {
            FirstName       = "Fatma",
            LastName        = "Gharbi",
            PhoneNumber     = "+21698112233",
            Password        = "Str0ngP@ss!",
            ConfirmPassword = "Str0ngP@ss!",
        };
        SetupJwt();
        SetupTransaction();

        _hasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(false);
        _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);
        _patients.Setup(p => p.AddAsync(It.IsAny<Patient>(), It.IsAny<CancellationToken>())).ReturnsAsync((Patient p, CancellationToken _) => p);
        _sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SmsResult(true));

        var sut = CreateSut();

        // Act
        var result = await sut.RegisterPatientAsync(request);

        // Assert — IsEmailTakenAsync must NOT have been called (no email provided)
        _users.Verify(u => u.IsEmailTakenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        result.User.Role.Should().Be(UserRole.Patient.ToString());
    }

    [Fact]
    public async Task RegisterPatientAsync_DuplicateEmail_ThrowsConflict()
    {
        // Arrange
        var request = ValidPatientRequest();
        _users.Setup(u => u.IsEmailTakenAsync(request.Email!.ToLower(), default)).ReturnsAsync(true);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RegisterPatientAsync(request))
            .Should().ThrowAsync<ConflictException>()
            .WithMessage("*email*");
    }

    [Fact]
    public async Task RegisterPatientAsync_DuplicatePhone_ThrowsConflict()
    {
        // Arrange
        var request = ValidPatientRequest();
        _users.Setup(u => u.IsEmailTakenAsync(request.Email!.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(true);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RegisterPatientAsync(request))
            .Should().ThrowAsync<ConflictException>()
            .WithMessage("*téléphone*");
    }

    [Fact]
    public async Task RegisterPatientAsync_SmsFailure_DoesNotPropagateException()
    {
        // Arrange
        var request = ValidPatientRequest();
        SetupJwt();
        SetupTransaction();

        _hasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _users.Setup(u => u.IsEmailTakenAsync(request.Email!.ToLower(), default)).ReturnsAsync(false);
        _users.Setup(u => u.IsPhoneTakenAsync(request.PhoneNumber!, default)).ReturnsAsync(false);
        _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);
        _patients.Setup(p => p.AddAsync(It.IsAny<Patient>(), It.IsAny<CancellationToken>())).ReturnsAsync((Patient p, CancellationToken _) => p);
        _sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("SMS provider error"));

        var sut = CreateSut();

        // Act & Assert
        var act = () => sut.RegisterPatientAsync(request);
        await act.Should().NotThrowAsync();
    }

    // =========================================================================
    // LoginAsync
    // =========================================================================

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokenPair()
    {
        // Arrange
        var user = new User
        {
            Id           = Guid.NewGuid(),
            Email        = "mehdi@clinique.tn",
            PasswordHash = "hashed-password",
            FirstName    = "Mehdi",
            LastName     = "Trabelsi",
            Role         = UserRole.Doctor,
            IsActive     = true,
        };

        SetupJwt();
        _users.Setup(u => u.GetByEmailOrPhoneAsync("mehdi@clinique.tn", default)).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("MyPassword1!", user.PasswordHash)).Returns(true);
        _users.Setup(u => u.Update(user));
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var sut = CreateSut();

        // Act
        var result = await sut.LoginAsync(new LoginRequest
        {
            Email    = "mehdi@clinique.tn",
            Password = "MyPassword1!",
        });

        // Assert
        result.AccessToken.Should().Be("access-token-xyz");
        result.RefreshToken.Should().Be("refresh-token-abc");
    }

    [Fact]
    public async Task LoginAsync_UserNotFound_ThrowsUnauthorized()
    {
        // Arrange
        _users.Setup(u => u.GetByEmailOrPhoneAsync(It.IsAny<string>(), default)).ReturnsAsync((User?)null);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.LoginAsync(new LoginRequest
            {
                Email    = "nobody@ghost.tn",
                Password = "pass",
            }))
            .Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorized()
    {
        // Arrange
        var user = new User
        {
            Id           = Guid.NewGuid(),
            Email        = "mehdi@clinique.tn",
            PasswordHash = "hashed-password",
            IsActive     = true,
        };

        _users.Setup(u => u.GetByEmailOrPhoneAsync("mehdi@clinique.tn", default)).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("wrong", user.PasswordHash)).Returns(false);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.LoginAsync(new LoginRequest
            {
                Email    = "mehdi@clinique.tn",
                Password = "wrong",
            }))
            .Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LoginAsync_InactiveAccount_ThrowsUnauthorized()
    {
        // Arrange
        var user = new User
        {
            Id           = Guid.NewGuid(),
            Email        = "mehdi@clinique.tn",
            PasswordHash = "hashed-password",
            IsActive     = false,   // deactivated
        };

        _users.Setup(u => u.GetByEmailOrPhoneAsync("mehdi@clinique.tn", default)).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("MyPassword1!", user.PasswordHash)).Returns(true);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.LoginAsync(new LoginRequest
            {
                Email    = "mehdi@clinique.tn",
                Password = "MyPassword1!",
            }))
            .Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("*deactivated*");
    }

    // =========================================================================
    // RefreshTokenAsync
    // =========================================================================

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_RotatesAndReturnsNewPair()
    {
        // Arrange
        var user = new User
        {
            Id                     = Guid.NewGuid(),
            Email                  = "mehdi@clinique.tn",
            RefreshToken           = "old-refresh",
            RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(3),
            IsActive               = true,
        };

        SetupJwt();
        _users.Setup(u => u.GetByRefreshTokenAsync("old-refresh", default)).ReturnsAsync(user);
        _users.Setup(u => u.Update(user));
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var sut = CreateSut();

        // Act
        var result = await sut.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "old-refresh" });

        // Assert
        result.RefreshToken.Should().Be("refresh-token-abc");
        user.RefreshToken.Should().Be("refresh-token-abc"); // rotated on entity
    }

    [Fact]
    public async Task RefreshTokenAsync_ExpiredToken_ThrowsUnauthorized()
    {
        // Arrange
        var user = new User
        {
            Id                     = Guid.NewGuid(),
            RefreshToken           = "expired-token",
            RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(-1),   // in the past
            IsActive               = true,
        };

        _users.Setup(u => u.GetByRefreshTokenAsync("expired-token", default)).ReturnsAsync(user);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "expired-token" }))
            .Should().ThrowAsync<UnauthorizedException>()
            .WithMessage("*expired*");
    }

    // =========================================================================
    // RevokeTokenAsync
    // =========================================================================

    [Fact]
    public async Task RevokeTokenAsync_ExistingUser_ClearsRefreshToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user   = new User { Id = userId, RefreshToken = "some-token" };

        _users.Setup(u => u.GetByIdAsync(userId, default)).ReturnsAsync(user);
        _users.Setup(u => u.Update(user));
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var sut = CreateSut();

        // Act
        await sut.RevokeTokenAsync(userId);

        // Assert
        user.RefreshToken.Should().BeNull();
        user.RefreshTokenExpiryTime.Should().BeNull();
    }

    [Fact]
    public async Task RevokeTokenAsync_UnknownUser_DoesNotThrow()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _users.Setup(u => u.GetByIdAsync(userId, default)).ReturnsAsync((User?)null);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.RevokeTokenAsync(userId))
            .Should().NotThrowAsync();
    }

    // =========================================================================
    // ForgotPasswordAsync
    // =========================================================================

    [Fact]
    public async Task ForgotPasswordAsync_PhoneNotFound_ReturnsSilentlyWithout200()
    {
        // Arrange — unknown phone number; _cache is loose (GetAsync<bool> returns false = not on cooldown)
        _users.Setup(u => u.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), default))
              .ReturnsAsync((User?)null);

        var sut = CreateSut();

        // Act — must complete without throwing (response stays 200, no enumeration leak)
        await sut.Invoking(s => s.ForgotPasswordAsync(new ForgotPasswordRequest { PhoneNumber = "+21699000000" }))
            .Should().NotThrowAsync();

        // Assert — SMS was never called
        _sms.Verify(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ForgotPasswordAsync_InactiveUser_ReturnsSilently()
    {
        // Arrange
        var inactiveUser = new User { Id = Guid.NewGuid(), PhoneNumber = "+21692000001", IsActive = false };
        _users.Setup(u => u.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), default))
              .ReturnsAsync(inactiveUser);

        var sut = CreateSut();

        // Act
        await sut.Invoking(s => s.ForgotPasswordAsync(new ForgotPasswordRequest { PhoneNumber = "+21692000001" }))
            .Should().NotThrowAsync();

        // Assert
        _sms.Verify(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ForgotPasswordAsync_ValidPhone_StoresOtpAndSendsSms()
    {
        // Arrange
        var phone = "+21692123456";
        var user  = new User { Id = Guid.NewGuid(), PhoneNumber = phone, IsActive = true };

        _users.Setup(u => u.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), default))
              .ReturnsAsync(user);
        _users.Setup(u => u.Update(It.IsAny<User>()));
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _sms.Setup(s => s.SendAsync(phone, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SmsResult(true));

        var sut = CreateSut();

        // Act
        await sut.ForgotPasswordAsync(new ForgotPasswordRequest { PhoneNumber = phone });

        // Assert — OTP stored and SMS dispatched
        _cache.Verify(c => c.SetAsync(
            It.Is<string>(k => k.Contains("auth:otp:")),
            It.IsAny<string>(),
            It.IsAny<TimeSpan?>(),
            It.IsAny<CancellationToken>()), Times.Once);

        _sms.Verify(s => s.SendAsync(phone, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ForgotPasswordAsync_SmsFailure_OtpStillStoredNoException()
    {
        // Arrange — SMS provider returns failure; OTP must still be stored and no exception thrown
        var phone = "+21692123456";
        var user  = new User { Id = Guid.NewGuid(), PhoneNumber = phone, IsActive = true };

        _users.Setup(u => u.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), default))
              .ReturnsAsync(user);
        _users.Setup(u => u.Update(It.IsAny<User>()));
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SmsResult(false, null, "Twilio down"));

        var sut = CreateSut();

        // Act — must not propagate the SMS exception
        await sut.Invoking(s => s.ForgotPasswordAsync(new ForgotPasswordRequest { PhoneNumber = phone }))
            .Should().NotThrowAsync();

        // OTP was stored before SMS was attempted
        _cache.Verify(c => c.SetAsync(
            It.Is<string>(k => k.Contains("auth:otp:")),
            It.IsAny<string>(),
            It.IsAny<TimeSpan?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ForgotPasswordAsync_OnCooldown_SkipsSmsAndOtpStore()
    {
        // Arrange — cooldown key is present (GetAsync<bool> returns true)
        var phone = "+21692123456";
        _cache.Setup(c => c.GetAsync<bool>(It.Is<string>(k => k.Contains("otp_cooldown")), default))
              .ReturnsAsync(true);

        var sut = CreateSut();

        // Act
        await sut.Invoking(s => s.ForgotPasswordAsync(new ForgotPasswordRequest { PhoneNumber = phone }))
            .Should().NotThrowAsync();

        // Assert — no OTP stored, no SMS sent
        _sms.Verify(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _cache.Verify(c => c.SetAsync(
            It.Is<string>(k => k.Contains("auth:otp:")),
            It.IsAny<string>(),
            It.IsAny<TimeSpan?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    // =========================================================================
    // ResetPasswordAsync
    // =========================================================================

    private static ResetPasswordRequest ValidResetRequest(string otp = "482910") => new()
    {
        PhoneNumber     = "+21692123456",
        Otp             = otp,
        NewPassword     = "NewP@ssw0rd!",
        ConfirmPassword = "NewP@ssw0rd!",
    };

    [Fact]
    public async Task ResetPasswordAsync_ExpiredOtp_ThrowsBusinessRule()
    {
        // Arrange — cache returns null AND DB fallback also returns null (OTP not found / expired)
        // _cache is loose, GetAsync<string> returns null by default
        _users.Setup(u => u.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(),
            It.IsAny<CancellationToken>()))
              .ReturnsAsync((User?)null);

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.ResetPasswordAsync(ValidResetRequest()))
            .Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*expiré*");
    }

    [Fact]
    public async Task ResetPasswordAsync_WrongOtp_ThrowsBusinessRuleAndIncrementsCounter()
    {
        // Arrange — stored OTP differs from submitted one
        _cache.Setup(c => c.GetAsync<string>(It.Is<string>(k => k.StartsWith("auth:otp:")), default))
              .ReturnsAsync("999999");    // stored OTP
        // attempts = 0 (default for loose mock)

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.ResetPasswordAsync(ValidResetRequest("111111")))
            .Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*incorrect*");

        // Attempt counter must have been incremented
        _cache.Verify(c => c.SetAsync(
            It.Is<string>(k => k.Contains("otp_attempts")),
            It.Is<int>(v => v == 1),
            It.IsAny<TimeSpan?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_MaxAttemptsReached_DeletesOtpAndThrowsLockout()
    {
        // Arrange — already at MaxOtpAttempts (5)
        _cache.Setup(c => c.GetAsync<string>(It.Is<string>(k => k.StartsWith("auth:otp:")), default))
              .ReturnsAsync("999999");
        _cache.Setup(c => c.GetAsync<int>(It.Is<string>(k => k.Contains("otp_attempts")), default))
              .ReturnsAsync(5);           // already at limit

        var sut = CreateSut();

        // Act & Assert
        await sut.Invoking(s => s.ResetPasswordAsync(ValidResetRequest("111111")))
            .Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*tentatives*");

        // Both OTP and attempts must be removed
        _cache.Verify(c => c.RemoveAsync(It.Is<string>(k => k.Contains("auth:otp:")), It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync(It.Is<string>(k => k.Contains("otp_attempts")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidOtp_UpdatesPasswordAndInvalidatesSessions()
    {
        // Arrange
        var phone  = "+21692123456";
        var userId = Guid.NewGuid();
        var user   = new User
        {
            Id                     = userId,
            PhoneNumber            = phone,
            PasswordHash           = "old-hash",
            RefreshToken           = "old-refresh",
            RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7),
            RefreshTokenIssuedAt   = DateTime.UtcNow.AddDays(-1),
            IsActive               = true,
        };

        _cache.Setup(c => c.GetAsync<string>(It.Is<string>(k => k.StartsWith("auth:otp:")), default))
              .ReturnsAsync("482910");   // stored OTP matches request
        // attempts = 0 by default

        _users.Setup(u => u.FirstOrDefaultAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), default))
              .ReturnsAsync(user);

        _hasher.Setup(h => h.Hash("NewP@ssw0rd!")).Returns("new-hash");
        _users.Setup(u => u.Update(user));
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var sut = CreateSut();

        // Act
        await sut.ResetPasswordAsync(ValidResetRequest("482910"));

        // Assert — password changed, sessions invalidated
        user.PasswordHash.Should().Be("new-hash");
        user.RefreshToken.Should().BeNull();
        user.RefreshTokenExpiryTime.Should().BeNull();
        user.RefreshTokenIssuedAt.Should().BeNull();

        // OTP and attempts must be consumed
        _cache.Verify(c => c.RemoveAsync(It.Is<string>(k => k.Contains("auth:otp:")), It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync(It.Is<string>(k => k.Contains("otp_attempts")), It.IsAny<CancellationToken>()), Times.Once);
    }
}
