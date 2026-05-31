using Xunit;
using DoctorConnect.Application.DTOs.Notifications;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Application.Services;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoctorConnect.UnitTests.Services;

/// <summary>
/// Unit tests for <see cref="NotificationService"/>.
/// Verifies that notifications are persisted and broadcast via SignalR.
/// </summary>
public class NotificationServiceTests
{
    // ── Fixture ───────────────────────────────────────────────────────────────

    private readonly Mock<IUnitOfWork>                   _uowMock     = new(MockBehavior.Strict);
    private readonly Mock<ISmsService>                   _smsMock     = new();
    private readonly Mock<IEmailService>                 _emailMock   = new();
    private readonly Mock<INotificationTemplateService>  _templateMock = new();
    private readonly Mock<ISignalRNotifier>              _signalRMock = new();
    private readonly Mock<INotificationRepository>       _notifRepo   = new(MockBehavior.Strict);
    private readonly Mock<IAppointmentRepository>        _apptRepo    = new(MockBehavior.Strict);
    private readonly Mock<IUserRepository>               _usersRepo   = new(MockBehavior.Strict);

    private NotificationService CreateSut()
    {
        _uowMock.Setup(u => u.Notifications).Returns(_notifRepo.Object);
        _uowMock.Setup(u => u.Appointments).Returns(_apptRepo.Object);
        _uowMock.Setup(u => u.Users).Returns(_usersRepo.Object);

        _templateMock
            .Setup(t => t.BuildSmsMessage(
                It.IsAny<NotificationType>(), It.IsAny<Language>(), It.IsAny<Dictionary<string, string>>()))
            .Returns("Test notification message");

        _signalRMock
            .Setup(s => s.SendToUserAsync(It.IsAny<string>(), It.IsAny<NotificationDto>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new NotificationService(
            _uowMock.Object,
            _smsMock.Object,
            _emailMock.Object,
            _templateMock.Object,
            _signalRMock.Object,
            NullLogger<NotificationService>.Instance);
    }

    private static readonly Guid _patientId = Guid.NewGuid();
    private static readonly Guid _doctorId  = Guid.NewGuid();
    private static readonly Guid _apptId    = Guid.NewGuid();

    private static User BuildUser(Guid id, UserRole role = UserRole.Patient) => new()
    {
        Id        = id,
        FirstName = "Test",
        LastName  = "User",
        Email     = "test@test.tn",
        Role      = role,
        IsActive  = true,
    };

    private static Appointment BuildAppointment() => new()
    {
        Id              = _apptId,
        PatientId       = _patientId,
        DoctorId        = _doctorId,
        AppointmentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
        StartTime       = new TimeOnly(10, 0),
        EndTime         = new TimeOnly(10, 30),
        Status          = AppointmentStatus.Pending,
        Doctor = new Doctor
        {
            Id     = _doctorId,
            User   = new User { FirstName = "Mehdi", LastName = "Trabelsi" },
        },
    };

    // ── NotifyAppointmentCreatedAsync ─────────────────────────────────────────

    [Fact]
    public async Task NotifyAppointmentCreatedAsync_WhenAppointmentExists_PersistsAndBroadcasts()
    {
        var sut  = CreateSut();
        var appt = BuildAppointment();
        var user = BuildUser(_patientId);

        _apptRepo
            .Setup(a => a.GetWithDetailsAsync(_apptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appt);

        _usersRepo
            .Setup(u => u.GetByIdAsync(_patientId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _notifRepo
            .Setup(n => n.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Notification n, CancellationToken _) => n);

        _uowMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _notifRepo
            .Setup(n => n.Update(It.IsAny<Notification>()));

        await sut.NotifyAppointmentCreatedAsync(_apptId, CancellationToken.None);

        // Notification must be persisted
        _notifRepo.Verify(n => n.AddAsync(It.Is<Notification>(
            x => x.UserId == _patientId && x.Type == NotificationType.AppointmentCreated),
            It.IsAny<CancellationToken>()), Times.Once);

        // SignalR must have been called
        _signalRMock.Verify(
            s => s.SendToUserAsync(_patientId.ToString(), It.IsAny<NotificationDto>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task NotifyAppointmentCreatedAsync_WhenAppointmentNotFound_DoesNothing()
    {
        var sut = CreateSut();

        _apptRepo
            .Setup(a => a.GetWithDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        // Should not throw
        await sut.NotifyAppointmentCreatedAsync(Guid.NewGuid(), CancellationToken.None);

        _notifRepo.Verify(n => n.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()), Times.Never);
        _signalRMock.Verify(s => s.SendToUserAsync(It.IsAny<string>(), It.IsAny<NotificationDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── NotifyDoctorRegisteredAsync ───────────────────────────────────────────

    [Fact]
    public async Task NotifyDoctorRegisteredAsync_DispatchesInAppNotificationToEachAdmin()
    {
        var sut     = CreateSut();
        var admin1  = BuildUser(Guid.NewGuid(), UserRole.Admin);
        var admin2  = BuildUser(Guid.NewGuid(), UserRole.Staff);
        var admins  = new List<User> { admin1, admin2 };

        _usersRepo
            .Setup(u => u.FindAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(admins);

        // Each DispatchAsync call → GetPreferencesAsync (Users.GetByIdAsync) + NotifRepo.Add + Save + SignalR
        _usersRepo
            .Setup(u => u.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => admins.FirstOrDefault(a => a.Id == id));

        _notifRepo
            .Setup(n => n.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Notification n, CancellationToken _) => n);

        _uowMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _notifRepo
            .Setup(n => n.Update(It.IsAny<Notification>()));

        await sut.NotifyDoctorRegisteredAsync("Dr. Mehdi Trabelsi", CancellationToken.None);

        // One notification row per admin
        _notifRepo.Verify(n => n.AddAsync(It.Is<Notification>(
            x => x.Type == NotificationType.DoctorPendingVerification && x.Channel == NotificationChannel.InApp),
            It.IsAny<CancellationToken>()),
            Times.Exactly(2));

        // SignalR broadcast per admin
        _signalRMock.Verify(
            s => s.SendToUserAsync(It.IsAny<string>(), It.IsAny<NotificationDto>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task NotifyDoctorRegisteredAsync_WhenNoAdmins_DoesNothing()
    {
        var sut = CreateSut();

        _usersRepo
            .Setup(u => u.FindAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<User>());

        await sut.NotifyDoctorRegisteredAsync("Dr. Nobody", CancellationToken.None);

        _notifRepo.Verify(n => n.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
