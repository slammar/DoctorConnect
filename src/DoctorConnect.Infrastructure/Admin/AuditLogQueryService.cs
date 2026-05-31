using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Admin;

public sealed class AuditLogQueryService : IAuditLogQueryService
{
    private readonly ApplicationDbContext _context;

    public AuditLogQueryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultDto<AuditLogDto>> SearchAsync(
        AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        var q = _context.AuditLogs.AsQueryable();

        if (query.UserId.HasValue)
            q = q.Where(a => a.UserId == query.UserId.Value);
        if (!string.IsNullOrWhiteSpace(query.EntityType))
            q = q.Where(a => a.EntityType == query.EntityType);
        if (!string.IsNullOrWhiteSpace(query.Action))
            q = q.Where(a => a.Action.Contains(query.Action));
        if (query.From.HasValue)
            q = q.Where(a => a.Timestamp >= query.From.Value);
        if (query.To.HasValue)
            q = q.Where(a => a.Timestamp <= query.To.Value);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(a => a.Timestamp)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => ToDto(a))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AuditLogDto>
        {
            Items      = items,
            TotalCount = total,
            Page       = query.Page,
            PageSize   = query.PageSize,
        };
    }

    public async Task<AuditLogDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var a = await _context.AuditLogs.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        return a is null ? null : ToDto(a);
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetEntityHistoryAsync(
        string entityType, string entityId, CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .Select(a => ToDto(a))
            .ToListAsync(cancellationToken);
    }

    private static AuditLogDto ToDto(Domain.Entities.AuditLog a) => new()
    {
        Id            = a.Id,
        Timestamp     = a.Timestamp,
        UserId        = a.UserId,
        UserEmail     = a.UserEmail,
        UserRole      = a.UserRole,
        Action        = a.Action,
        EntityType    = a.EntityType,
        EntityId      = a.EntityId,
        OldValue      = a.OldValue,
        NewValue      = a.NewValue,
        IpAddress     = a.IpAddress,
        CorrelationId = a.CorrelationId,
        IsSuccess     = a.IsSuccess,
        ErrorMessage  = a.ErrorMessage,
    };
}
