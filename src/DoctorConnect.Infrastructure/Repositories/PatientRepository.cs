using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class PatientRepository : GenericRepository<Patient>, IPatientRepository
{
    public PatientRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Patient?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task<(IReadOnlyList<Patient> Items, int Total)> SearchAsync(
        string? search, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Include(p => p.User).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                (p.User.FirstName + " " + p.User.LastName).ToLower().Contains(term) ||
                (p.User.Email != null && p.User.Email.ToLower().Contains(term)) ||
                (p.User.PhoneNumber != null && p.User.PhoneNumber.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.User.LastName)
            .ThenBy(p => p.User.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
