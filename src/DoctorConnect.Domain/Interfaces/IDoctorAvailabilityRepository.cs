using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Domain.Interfaces;

/// <summary>
/// Repository for <see cref="DoctorAvailability"/> — the doctor's recurring weekly schedule.
/// </summary>
public interface IDoctorAvailabilityRepository : IRepository<DoctorAvailability>
{
    /// <summary>
    /// Returns all non-deleted availability slots for a doctor, ordered by
    /// day-of-week then start time.
    /// </summary>
    Task<IReadOnlyList<DoctorAvailability>> GetByDoctorIdAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single slot that belongs to the given doctor, or null.
    /// Uses AsTracking so the caller can modify and save.
    /// </summary>
    Task<DoctorAvailability?> GetByIdForDoctorAsync(
        Guid slotId,
        Guid doctorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns true when a non-cancelled slot for <paramref name="doctorId"/> on
    /// <paramref name="dayOfWeek"/> overlaps with [<paramref name="startTime"/>,
    /// <paramref name="endTime"/>).
    /// <paramref name="excludeId"/> is excluded from the check (for update scenarios).
    /// </summary>
    Task<bool> HasOverlapAsync(
        Guid doctorId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically replaces the doctor's entire schedule:
    /// soft-deletes every existing slot and inserts the new ones.
    /// Must be called inside a transaction.
    /// </summary>
    Task BulkReplaceAsync(
        Guid doctorId,
        IEnumerable<DoctorAvailability> newSlots,
        CancellationToken cancellationToken = default);
}
