using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class AvailabilityRepository : GenericRepository<DoctorAvailability>, IDoctorAvailabilityRepository
{
    public AvailabilityRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IReadOnlyList<DoctorAvailability>> GetByDoctorIdAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId)
            .OrderBy(a => a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .ToListAsync(cancellationToken);

    public async Task<DoctorAvailability?> GetByIdForDoctorAsync(
        Guid slotId,
        Guid doctorId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .AsTracking()
            .FirstOrDefaultAsync(
                a => a.Id == slotId && a.DoctorId == doctorId,
                cancellationToken);

    /// <summary>
    /// Two intervals [s1, e1) and [s2, e2) overlap when s1 &lt; e2 AND e1 &gt; s2.
    /// Excludes soft-deleted and the optional <paramref name="excludeId"/> slot.
    /// </summary>
    public async Task<bool> HasOverlapAsync(
        Guid doctorId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(a =>
            a.DoctorId  == doctorId
            && a.DayOfWeek == dayOfWeek
            && a.IsActive
            && a.StartTime < endTime
            && a.EndTime   > startTime);

        if (excludeId.HasValue)
            query = query.Where(a => a.Id != excludeId.Value);

        return await query.AnyAsync(cancellationToken);
    }

    /// <summary>
    /// Soft-deletes all existing slots for <paramref name="doctorId"/>, then
    /// bulk-inserts <paramref name="newSlots"/>.
    /// The caller must wrap this in a transaction via
    /// <c>UnitOfWork.ExecuteInTransactionAsync</c>.
    /// </summary>
    public async Task BulkReplaceAsync(
        Guid doctorId,
        IEnumerable<DoctorAvailability> newSlots,
        CancellationToken cancellationToken = default)
    {
        // Soft-delete existing slots in a single UPDATE statement.
        // EF Core 7+ ExecuteUpdateAsync avoids loading all rows into memory.
        await _dbSet
            .Where(a => a.DoctorId == doctorId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(a => a.IsDeleted, true)
                       .SetProperty(a => a.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        await _dbSet.AddRangeAsync(newSlots, cancellationToken);
    }
}
