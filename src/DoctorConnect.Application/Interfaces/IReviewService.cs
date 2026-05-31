using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Reviews;

namespace DoctorConnect.Application.Interfaces;

public interface IReviewService
{
    Task<ReviewDto> CreateAsync(Guid patientUserId, CreateReviewRequest request, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ReviewDto>> GetByDoctorIdAsync(Guid doctorId, GetDoctorReviewsQuery query, CancellationToken cancellationToken = default);

    Task<ReviewDto> UpdateAsync(Guid reviewId, Guid patientUserId, UpdateReviewRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid reviewId, Guid userId, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ReviewDto>> GetPendingAsync(GetPendingReviewsQuery query, CancellationToken cancellationToken = default);

    Task<ReviewDto> ModerateAsync(Guid reviewId, Guid adminUserId, ModerateReviewRequest request, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ReviewDto>> GetPendingForDoctorAsync(Guid doctorUserId, GetPendingReviewsQuery query, CancellationToken cancellationToken = default);

    Task DoctorModerateAsync(Guid reviewId, Guid doctorUserId, bool approve, CancellationToken cancellationToken = default);
}
