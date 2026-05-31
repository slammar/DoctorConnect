using DoctorConnect.Application.DTOs.Admin;

namespace DoctorConnect.Application.Interfaces;

public interface IAdminStatsService
{
    Task<AdminDashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DataPoint>> GetAppointmentsOverTimeAsync(DateTime from, DateTime to, string groupBy, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DataPoint>> GetRevenueOverTimeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SpecialtyStatDto>> GetSpecialtyStatsAsync(CancellationToken cancellationToken = default);
}
