using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
{
    public NotificationRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Notification>> GetByUserIdAsync(
        Guid userId, int page, int pageSize,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

    public async Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _dbSet.CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetPendingRetriableAsync(
        int maxRetries, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-1);
        return await _dbSet
            .Where(n => !n.IsSent && n.RetryCount < maxRetries && n.CreatedAt >= cutoff)
            .Include(n => n.User)
            .OrderBy(n => n.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
