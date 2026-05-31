using Xunit;
using DoctorConnect.Application.DTOs.Appointments;
using DoctorConnect.Application.Services;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Application.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoctorConnect.UnitTests.Services;

/// <summary>
/// Unit tests for <see cref="AppointmentService"/>.
/// All dependencies are mocked — no database or network calls.
/// </summary>
public class AppointmentServiceTests
{
    // ── Fixture ───────────────────────────────────────────────────────────────

    private readonly Mock<IUnitOfWork>           _uowMock      = new(MockBehavior.Strict);
    private readonly Mock<ICacheService>         _cacheMock    = new();
    private readonly Mock<INotificationService>  _notifMock    = new();
    private readonly ILogger<AppointmentService> _logger       = NullLogger<AppointmentService>.Instance;

    private AppointmentService CreateSut() =>
        new(_uowMock.Object, _cacheMock.Object, _notifMock.Object, _logger);

    // ── Static helpers ────────────────────────────────────────────────────────

    private static readonly Guid _patientUserId = Guid.NewGuid();
    private static readonly Guid _doctorId      = Guid.NewGuid();
    private static readonly Guid _doctorUserId  = Guid.NewGuid();

    /// <summary>
    /// Builds the patient's User record.
    /// Appointment.Patient is a User (FK → Users), not the Patient profile entity.
    /// </summary>
    private static User BuildPatientUser() => new()
    {
        Id          = _patientUserId,
        FirstName   = "Amine",
        LastName    = "Ben Salah",
        Email       = "amine@test.tn",
        Role        = UserRole.Patient,
    };

    private static Doctor BuildAvailableDoctor() => new()
    {
        Id     = _doctorId,
        UserId = _doctorUserId,
        IsAvailable              = true,
        ConsultationDurationMinutes = 30,
        User = new User { Id = _doctorUserId, FirstName = "Mehdi", LastName = "Trabelsi", Email = "mehdi@test.tn" },
        Availabilities = new List<DoctorAvailability>
        {
            new()
            {
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(8, 0),
                EndTime   = new TimeOnly(18, 0),
                IsActive  = true,
            }
        }
    };

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_WhenScheduledAtIsLessThan30MinInFuture_ThrowsBusinessRuleException()
    {
        var sut     = CreateSut();
        var request = new CreateAppointmentRequest
        {
            DoctorId    = _doctorId,
            ScheduledAt = DateTime.UtcNow.AddMinutes(20), // < 30 min
        };

        var act = () => sut.CreateAsync(_patientUserId, request, CancellationToken.None);

        await act.Should()
            .ThrowAsync<BusinessRuleException>()
            .WithMessage("*30 minutes*");
    }

    [Fact]
    public async Task CreateAsync_WhenPatientNotFound_ThrowsNotFoundException()
    {
        var sut     = CreateSut();
        var request = new CreateAppointmentRequest
        {
            DoctorId    = _doctorId,
            ScheduledAt = DateTime.UtcNow.AddHours(2),
        };

        _uowMock
            .Setup(u => u.Patients.FirstOrDefaultAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Patient, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Patient?)null);

        var act = () => sut.CreateAsync(_patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Patient*");
    }

    [Fact]
    public async Task CreateAsync_WhenDoctorIsNotAvailable_ThrowsBusinessRuleException()
    {
        var sut     = CreateSut();
        var request = new CreateAppointmentRequest
        {
            DoctorId    = _doctorId,
            ScheduledAt = DateTime.UtcNow.AddHours(2),
        };

        var patient = new Patient { Id = Guid.NewGuid(), UserId = _patientUserId };
        var doctor  = BuildAvailableDoctor();
        doctor.IsAvailable = false;

        _uowMock
            .Setup(u => u.Patients.FirstOrDefaultAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Patient, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(patient);

        _uowMock
            .Setup(u => u.Doctors.GetWithUserAsync(_doctorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);

        var act = () => sut.CreateAsync(_patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*not accepting appointments*");
    }

    [Fact]
    public async Task CreateAsync_WhenSlotOutsideDoctorWorkingHours_ThrowsBusinessRuleException()
    {
        // Schedule on a Sunday (no availability defined for Sunday)
        var nextSunday = GetNextWeekday(DayOfWeek.Sunday);
        var sut     = CreateSut();
        var request = new CreateAppointmentRequest
        {
            DoctorId    = _doctorId,
            ScheduledAt = nextSunday.AddHours(10),
        };

        var patient = new Patient { Id = Guid.NewGuid(), UserId = _patientUserId };
        var doctor  = BuildAvailableDoctor(); // only available Monday

        _uowMock
            .Setup(u => u.Patients.FirstOrDefaultAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Patient, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(patient);

        _uowMock
            .Setup(u => u.Doctors.GetWithUserAsync(_doctorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);

        var act = () => sut.CreateAsync(_patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*working hours*");
    }

    [Fact]
    public async Task CreateAsync_WhenSlotAlreadyTaken_ThrowsConflictException()
    {
        // Valid slot, but conflicting booking exists
        var nextMonday  = GetNextWeekday(DayOfWeek.Monday);
        var scheduledAt = nextMonday.Date.AddHours(10); // 10:00 Monday
        var sut         = CreateSut();
        var request     = new CreateAppointmentRequest
        {
            DoctorId    = _doctorId,
            ScheduledAt = scheduledAt,
        };

        var patient = new Patient { Id = Guid.NewGuid(), UserId = _patientUserId };
        var doctor  = BuildAvailableDoctor();

        SetupSuccessfulPatientAndDoctor(patient, doctor);

        _uowMock
            .Setup(u => u.Appointments.HasConflictAsync(
                _doctorId,
                scheduledAt,
                scheduledAt.AddMinutes(30),
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true); // conflict!

        var act = () => sut.CreateAsync(_patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*already booked*");
    }

    // ── CancelAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CancelAsync_WhenLessThan2HoursBeforeAppointment_ThrowsBusinessRuleException()
    {
        var appointmentId  = Guid.NewGuid();
        var sut            = CreateSut();

        // Appointment starts in 90 minutes — within the 2-hour cancellation window
        var soonDateTime   = DateTime.UtcNow.AddMinutes(90);

        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,   // FK → Users.UserId
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(soonDateTime),
            StartTime       = TimeOnly.FromDateTime(soonDateTime),
            EndTime         = TimeOnly.FromDateTime(soonDateTime.AddMinutes(30)),
            Status          = AppointmentStatus.Confirmed,
            Patient         = BuildPatientUser(),           // Patient nav is User
            Doctor          = BuildAvailableDoctor(),
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(
                appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var request = new CancelAppointmentRequest { Reason = "Cannot make it today." };

        var act = () => sut.CancelAsync(appointmentId, _patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*2 hour*");
    }

    [Fact]
    public async Task CancelAsync_WhenAppointmentAlreadyCompleted_ThrowsBusinessRuleException()
    {
        var appointmentId  = Guid.NewGuid();
        var sut            = CreateSut();
        var futureDate     = DateTime.UtcNow.AddDays(1);

        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(futureDate),
            StartTime       = TimeOnly.FromDateTime(futureDate),
            EndTime         = TimeOnly.FromDateTime(futureDate.AddMinutes(30)),
            Status          = AppointmentStatus.Completed, // already done
            Patient         = BuildPatientUser(),
            Doctor          = BuildAvailableDoctor(),
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(
                appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var request = new CancelAppointmentRequest { Reason = "Changed my mind." };

        var act = () => sut.CancelAsync(appointmentId, _patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*Completed*");
    }

    [Fact]
    public async Task CancelAsync_WhenThirdPartyTriesToCancel_ThrowsUnauthorizedException()
    {
        var appointmentId  = Guid.NewGuid();
        var unauthorizedId = Guid.NewGuid(); // neither patient nor doctor
        var sut            = CreateSut();
        var futureDate     = DateTime.UtcNow.AddDays(1);

        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(futureDate),
            StartTime       = TimeOnly.FromDateTime(futureDate),
            EndTime         = TimeOnly.FromDateTime(futureDate.AddMinutes(30)),
            Status          = AppointmentStatus.Confirmed,
            Patient         = BuildPatientUser(),
            Doctor          = BuildAvailableDoctor(),
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(
                appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var request = new CancelAppointmentRequest { Reason = "Unauthorised cancel attempt." };

        var act = () => sut.CancelAsync(appointmentId, unauthorizedId, request, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // ── ConfirmAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task ConfirmAsync_WhenNotTheDoctorsAppointment_ThrowsForbiddenException()
    {
        var appointmentId = Guid.NewGuid();
        var otherDoctorId = Guid.NewGuid(); // wrong doctor
        var sut           = CreateSut();
        var futureDate    = DateTime.UtcNow.AddDays(1);

        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(futureDate),
            StartTime       = TimeOnly.FromDateTime(futureDate),
            EndTime         = TimeOnly.FromDateTime(futureDate.AddMinutes(30)),
            Status          = AppointmentStatus.Pending,
            Patient         = BuildPatientUser(),
            Doctor          = BuildAvailableDoctor(),
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var act = () => sut.ConfirmAsync(appointmentId, otherDoctorId, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task ConfirmAsync_WhenAppointmentAlreadyConfirmed_ThrowsBusinessRuleException()
    {
        var appointmentId = Guid.NewGuid();
        var sut           = CreateSut();
        var futureDate    = DateTime.UtcNow.AddDays(1);

        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(futureDate),
            StartTime       = TimeOnly.FromDateTime(futureDate),
            EndTime         = TimeOnly.FromDateTime(futureDate.AddMinutes(30)),
            Status          = AppointmentStatus.Confirmed, // already confirmed
            Patient         = BuildPatientUser(),
            Doctor          = BuildAvailableDoctor(),
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var act = () => sut.ConfirmAsync(appointmentId, _doctorUserId, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*pending*");
    }

    // ── CompleteAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task CompleteAsync_WhenNotTheDoctorsAppointment_ThrowsForbiddenException()
    {
        var appointmentId = Guid.NewGuid();
        var otherDoctorId = Guid.NewGuid();
        var sut           = CreateSut();
        var futureDate    = DateTime.UtcNow.AddDays(1);

        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(futureDate),
            StartTime       = TimeOnly.FromDateTime(futureDate),
            EndTime         = TimeOnly.FromDateTime(futureDate.AddMinutes(30)),
            Status          = AppointmentStatus.Confirmed,
            Patient         = BuildPatientUser(),
            Doctor          = BuildAvailableDoctor(),
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var act = () => sut.CompleteAsync(appointmentId, otherDoctorId, null, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task CompleteAsync_WhenStatusIsPending_ThrowsBusinessRuleException()
    {
        var appointmentId = Guid.NewGuid();
        var sut           = CreateSut();
        var futureDate    = DateTime.UtcNow.AddDays(1);

        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(futureDate),
            StartTime       = TimeOnly.FromDateTime(futureDate),
            EndTime         = TimeOnly.FromDateTime(futureDate.AddMinutes(30)),
            Status          = AppointmentStatus.Pending, // not confirmed yet
            Patient         = BuildPatientUser(),
            Doctor          = BuildAvailableDoctor(),
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var act = () => sut.CompleteAsync(appointmentId, _doctorUserId, null, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*confirmed*");
    }

    // ── RescheduleAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task RescheduleAsync_WhenNewTimeIsLessThan30MinInFuture_ThrowsBusinessRuleException()
    {
        var sut     = CreateSut();
        var request = new RescheduleAppointmentRequest
        {
            NewScheduledAt = DateTime.UtcNow.AddMinutes(10), // too soon
        };

        var act = () => sut.RescheduleAsync(Guid.NewGuid(), _patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*30 minutes*");
    }

    [Fact]
    public async Task RescheduleAsync_WhenNewSlotConflicts_ThrowsConflictException()
    {
        var appointmentId = Guid.NewGuid();
        var nextMonday    = GetNextWeekday(DayOfWeek.Monday);
        var newTime       = nextMonday.Date.AddHours(11);
        var sut           = CreateSut();
        var futureDate    = DateTime.UtcNow.AddDays(1);

        var doctor = BuildAvailableDoctor();
        var appointment = new Appointment
        {
            Id              = appointmentId,
            PatientId       = _patientUserId,
            DoctorId        = _doctorId,
            AppointmentDate = DateOnly.FromDateTime(futureDate),
            StartTime       = TimeOnly.FromDateTime(futureDate),
            EndTime         = TimeOnly.FromDateTime(futureDate.AddMinutes(30)),
            Status          = AppointmentStatus.Confirmed,
            Patient         = BuildPatientUser(),
            Doctor          = doctor,
        };

        _uowMock
            .Setup(u => u.Appointments.GetWithDetailsAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        _uowMock
            .Setup(u => u.Appointments.HasConflictAsync(
                _doctorId,
                newTime,
                newTime.AddMinutes(30),
                appointmentId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new RescheduleAppointmentRequest { NewScheduledAt = newTime };

        var act = () => sut.RescheduleAsync(appointmentId, _patientUserId, request, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SetupSuccessfulPatientAndDoctor(Patient patient, Doctor doctor)
    {
        _uowMock
            .Setup(u => u.Patients.FirstOrDefaultAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Patient, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(patient);

        _uowMock
            .Setup(u => u.Doctors.GetWithUserAsync(_doctorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);
    }

    private static DateTime GetNextWeekday(DayOfWeek day)
    {
        var date = DateTime.UtcNow.Date.AddDays(1);
        while (date.DayOfWeek != day) date = date.AddDays(1);
        return date;
    }
}
