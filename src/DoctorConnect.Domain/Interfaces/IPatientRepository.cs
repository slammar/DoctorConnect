using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Domain.Interfaces;

public interface IPatientRepository : IRepository<Patient>
{
    Task<Patient?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Patient> Items, int Total)> SearchAsync(
        string? search, int page, int pageSize,
        CancellationToken cancellationToken = default);
}
