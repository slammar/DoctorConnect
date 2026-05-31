using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Doctors;

namespace DoctorConnect.Application.Interfaces;

public interface IAdminService
{
    /// <summary>Admin creates a full doctor account (User + Doctor profile). Doctor starts unverified.</summary>
    Task<DoctorDetailDto> CreateDoctorAsync(
        AdminCreateDoctorRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Returns all doctors that have not yet been verified or rejected.</summary>
    Task<PagedResultDto<PendingDoctorDto>> GetPendingDoctorsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Approves or rejects a doctor account.
    /// Approval: sets IsVerified = true, IsAvailable = true.
    /// Rejection: sets IsActive = false on the linked User account.
    /// </summary>
    Task VerifyDoctorAsync(
        Guid doctorId,
        VerifyDoctorRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken = default);
}
