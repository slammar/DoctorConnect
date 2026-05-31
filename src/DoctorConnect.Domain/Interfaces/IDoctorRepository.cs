using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Interfaces;

public interface IDoctorRepository : IRepository<Doctor>
{
    /// <summary>
    /// Filtered, sorted, and paginated doctor search.
    /// All filters are applied in SQL; distance sort uses the Equirectangular approximation.
    /// Date filter checks DoctorAvailability.DayOfWeek and full-day BlockedTime entries.
    /// </summary>
    Task<(IReadOnlyList<Doctor> Items, int TotalCount)> SearchAsync(
        string? searchTerm,
        Guid? specialtyId,
        string? city,
        DateOnly? date,
        double? minRating,
        double? latitude,
        double? longitude,
        DoctorSortBy sortBy,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Doctor?> GetWithUserAsync(Guid doctorId, CancellationToken cancellationToken = default);
    Task<bool> IsLicenseNumberTakenAsync(string licenseNumber, CancellationToken cancellationToken = default);

    /// <summary>Returns unverified, active-user doctors ordered by registration date (oldest first).</summary>
    Task<(IReadOnlyList<Doctor> Items, int TotalCount)> GetPendingAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the doctor profile whose <c>UserId</c> matches the given user.
    /// Used for ownership verification on write operations.
    /// </summary>
    Task<Doctor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Returns all non-deleted blocked times for a doctor, ordered by start time ascending.</summary>
    Task<IReadOnlyList<BlockedTime>> GetBlockedTimesAsync(Guid doctorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes a blocked time.
    /// Returns <c>false</c> when the record is not found or does not belong to the doctor.
    /// </summary>
    Task<bool> DeleteBlockedTimeAsync(Guid doctorId, Guid blockedTimeId, CancellationToken cancellationToken = default);
}
