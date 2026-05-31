using DoctorConnect.Application.DTOs.Notifications;

namespace DoctorConnect.Application.Interfaces;

/// <summary>
/// Thin abstraction over SignalR so the Application layer has no direct
/// dependency on Microsoft.AspNetCore.SignalR.
/// Implemented in the API layer by <c>HubContextSignalRNotifier</c>.
/// </summary>
public interface ISignalRNotifier
{
    Task SendToUserAsync(string userId, NotificationDto notification, CancellationToken cancellationToken = default);
}
