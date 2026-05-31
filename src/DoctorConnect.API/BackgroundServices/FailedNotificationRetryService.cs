using DoctorConnect.Application.Interfaces;

namespace DoctorConnect.API.BackgroundServices;

public class FailedNotificationRetryService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FailedNotificationRetryService> _logger;

    public FailedNotificationRetryService(
        IServiceScopeFactory scopeFactory,
        ILogger<FailedNotificationRetryService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("FailedNotificationRetryService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(Interval, stoppingToken);

            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();

                // NotificationService.RetryFailedAsync is internal — call via cast
                var svc = scope.ServiceProvider.GetRequiredService<INotificationService>();
                await svc.RetryFailedAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in FailedNotificationRetryService tick.");
            }
        }
    }
}
