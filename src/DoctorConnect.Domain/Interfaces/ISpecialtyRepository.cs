using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Domain.Interfaces;

public interface ISpecialtyRepository : IRepository<Specialty>
{
    /// <summary>Returns a specialty by its unique code (CI_AI comparison).</summary>
    Task<Specialty?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a code is already used by another specialty.
    /// Pass <paramref name="excludeId"/> when validating an update to exclude the current record.
    /// </summary>
    Task<bool> IsCodeTakenAsync(
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Paginated list — admin view (optionally includes inactive).</summary>
    Task<(IReadOnlyList<Specialty> Items, int TotalCount)> GetPagedAsync(
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Returns a map of SpecialtyId → verified doctor count for all active specialties.</summary>
    Task<Dictionary<Guid, int>> GetDoctorCountsBySpecialtyAsync(
        CancellationToken cancellationToken = default);
}
