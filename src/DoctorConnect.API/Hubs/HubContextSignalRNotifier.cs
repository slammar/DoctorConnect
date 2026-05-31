using DoctorConnect.Application.DTOs.Notifications;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace DoctorConnect.API.Hubs;

public class HubContextSignalRNotifier : ISignalRNotifier
{
    private readonly IHubContext<NotificationHub> _hub;

    public HubContextSignalRNotifier(IHubContext<NotificationHub> hub)
    {
        _hub = hub;
    }

    public Task SendToUserAsync(
        string userId,
        NotificationDto notification,
        CancellationToken cancellationToken = default)
        => _hub.Clients
            .Group($"user-{userId}")
            .SendAsync("NewNotification", notification, cancellationToken);
}
