using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Interfaces;

namespace DoctorConnect.API.BackgroundServices;

public class AppointmentReminderService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppointmentReminderService> _logger;

    public AppointmentReminderService(
        IServiceScopeFactory scopeFactory,
        ILogger<AppointmentReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AppointmentReminderService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(Interval, stoppingToken);

            try
            {
                await SendRemindersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in AppointmentReminderService tick.");
            }
        }
    }

    private async Task SendRemindersAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var uow          = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var notifService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        // Target: appointments within the next 24–25 hours
        var windowEnd = DateTime.UtcNow.AddHours(25);
        var due = await uow.Appointments.GetUpcomingReminderableAsync(windowEnd, ct);

        if (due.Count == 0) return;

        _logger.LogInformation("ReminderService: {Count} appointments need reminders.", due.Count);

        foreach (var appt in due)
        {
            var patientId   = appt.PatientId;
            var doctorName  = appt.Doctor?.User is { } du
                ? $"Dr. {du.FirstName} {du.LastName}"
                : "le médecin";
            var date = appt.AppointmentDate.ToString("dd/MM/yyyy");
            var time = appt.StartTime.ToString("HH:mm");

            var tokens = new Dictionary<string, string>
            {
                ["DoctorName"] = doctorName,
                ["Date"]       = date,
                ["Time"]       = time,
            };

            try
            {
                await notifService.DispatchAsync(
                    patientId,
                    NotificationType.AppointmentReminder,
                    NotificationChannel.SMS,
                    tokens,
                    appt.Id,
                    ct);

                // Mark reminder sent so this appointment is skipped next tick
                appt.ReminderSentAt = DateTime.UtcNow;
                uow.Appointments.Update(appt);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to dispatch reminder for appointment {AppointmentId}.", appt.Id);
            }
        }

        await uow.SaveChangesAsync(ct);
    }
}
