using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Domain.Interfaces;

public interface INotificationRepository : IRepository<Notification>
{
    Task<IReadOnlyList<Notification>> GetByUserIdAsync(
        Guid userId, int page, int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> GetPendingRetriableAsync(
        int maxRetries, CancellationToken cancellationToken = default);
}
