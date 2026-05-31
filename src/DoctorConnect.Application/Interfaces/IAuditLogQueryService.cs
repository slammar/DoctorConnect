using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;

namespace DoctorConnect.Application.Interfaces;

public interface IAuditLogQueryService
{
    Task<PagedResultDto<AuditLogDto>> SearchAsync(AuditLogQuery query, CancellationToken cancellationToken = default);
    Task<AuditLogDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLogDto>> GetEntityHistoryAsync(string entityType, string entityId, CancellationToken cancellationToken = default);
}
