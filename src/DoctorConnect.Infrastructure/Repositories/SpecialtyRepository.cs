using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class SpecialtyRepository : GenericRepository<Specialty>, ISpecialtyRepository
{
    public SpecialtyRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Specialty?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Code == code.ToUpper().Trim(), cancellationToken);

    public async Task<bool> IsCodeTakenAsync(
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalised = code.ToUpper().Trim();
        return await _dbSet
            .IgnoreQueryFilters()   // check even soft-deleted entries to prevent reuse
            .AnyAsync(s =>
                s.Code == normalised && (excludeId == null || s.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<(IReadOnlyList<Specialty> Items, int TotalCount)> GetPagedAsync(
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsNoTracking();

        if (!includeInactive)
            query = query.Where(s => s.IsActive);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.NameFr)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<Dictionary<Guid, int>> GetDoctorCountsBySpecialtyAsync(
        CancellationToken cancellationToken = default)
        => await _dbSet
            .AsNoTracking()
            .Select(s => new
            {
                s.Id,
                Count = s.Doctors.Count(d => !d.IsDeleted && d.IsVerified)
            })
            .ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);
}
