using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Interfaces;

namespace DoctorConnect.API.BackgroundServices;

public class NoShowDetectionService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);
    private const int GracePeriodMinutes = 30;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NoShowDetectionService> _logger;

    public NoShowDetectionService(
        IServiceScopeFactory scopeFactory,
        ILogger<NoShowDetectionService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NoShowDetectionService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(Interval, stoppingToken);

            try
            {
                await DetectNoShowsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in NoShowDetectionService tick.");
            }
        }
    }

    private async Task DetectNoShowsAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var uow  = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var sms  = scope.ServiceProvider.GetRequiredService<ISmsService>();

        var expired = await uow.Appointments.GetConfirmedExpiredAsync(GracePeriodMinutes, ct);

        if (expired.Count == 0) return;

        _logger.LogInformation("NoShow detection: {Count} expired appointments found.", expired.Count);

        foreach (var appt in expired)
        {
            appt.Status = AppointmentStatus.NoShow;
        }

        await uow.SaveChangesAsync(ct);

        foreach (var appt in expired)
        {
            var patientPhone = appt.Patient?.PhoneNumber;
            var doctorPhone  = appt.Doctor?.User?.PhoneNumber;
            var date         = appt.AppointmentDate.ToString("dd/MM/yyyy");
            var time         = appt.StartTime.ToString("HH:mm");

            if (!string.IsNullOrWhiteSpace(patientPhone))
            {
                await TrySendAsync(sms, patientPhone,
                    $"Votre rendez-vous du {date} à {time} a été marqué comme non-présenté.", ct);
            }

            if (!string.IsNullOrWhiteSpace(doctorPhone))
            {
                var patientName = appt.Patient?.FullName ?? "Patient";
                await TrySendAsync(sms, doctorPhone,
                    $"Le patient {patientName} ne s'est pas présenté au rendez-vous du {date} à {time}.", ct);
            }
        }
    }

    private async Task TrySendAsync(ISmsService sms, string phone, string message, CancellationToken ct)
    {
        try
        {
            await sms.SendAsync(phone, message, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send NoShow SMS to {Phone}.", phone);
        }
    }
}
