using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Domain.Interfaces;

public interface IReviewRepository : IRepository<Review>
{
    Task<IReadOnlyList<Review>> GetByDoctorIdAsync(
        Guid doctorId, int page, int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountByDoctorIdAsync(Guid doctorId, CancellationToken cancellationToken = default);

    Task<double> GetAverageRatingAsync(Guid doctorId, CancellationToken cancellationToken = default);

    Task<bool> HasReviewForAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Review> Items, int Total)> GetPendingAsync(
        int page, int pageSize, bool reportedOnly,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Review> Items, int Total)> GetPendingByDoctorIdAsync(
        Guid doctorId, int page, int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountVerifiedByDoctorIdAsync(Guid doctorId, CancellationToken cancellationToken = default);
}
