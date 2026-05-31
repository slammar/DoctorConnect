using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Specialties;

namespace DoctorConnect.Application.Interfaces;

public interface ISpecialtyService
{
    // ── Admin ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Paginated list for admin panel. Pass <paramref name="includeInactive"/> = true
    /// to see deactivated specialties.
    /// </summary>
    Task<PagedResultDto<SpecialtyAdminDto>> GetAllAsync(
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<SpecialtyAdminDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<SpecialtyAdminDto> CreateAsync(
        CreateSpecialtyRequest request,
        Guid createdBy,
        CancellationToken cancellationToken = default);

    Task<SpecialtyAdminDto> UpdateAsync(
        Guid id,
        UpdateSpecialtyRequest request,
        Guid updatedBy,
        CancellationToken cancellationToken = default);

    /// <summary>Toggles <c>IsActive</c>. Deactivated specialties are hidden from public search.</summary>
    Task<SpecialtyAdminDto> ToggleActiveAsync(
        Guid id,
        Guid updatedBy,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes the specialty.
    /// Throws <see cref="Domain.Exceptions.BusinessRuleException"/> when active doctors
    /// are still registered under the specialty.
    /// </summary>
    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
