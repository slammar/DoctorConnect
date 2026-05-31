using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class ReviewRepository : GenericRepository<Review>, IReviewRepository
{
    public ReviewRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Review>> GetByDoctorIdAsync(
        Guid doctorId, int page, int pageSize,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Where(r => r.DoctorId == doctorId && r.IsVerified)
            .Include(r => r.Patient)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

    public async Task<int> CountByDoctorIdAsync(Guid doctorId, CancellationToken cancellationToken = default)
        => await _dbSet.CountAsync(r => r.DoctorId == doctorId && r.IsVerified, cancellationToken);

    public async Task<int> CountVerifiedByDoctorIdAsync(Guid doctorId, CancellationToken cancellationToken = default)
        => await _dbSet.CountAsync(r => r.DoctorId == doctorId && r.IsVerified, cancellationToken);

    public async Task<double> GetAverageRatingAsync(Guid doctorId, CancellationToken cancellationToken = default)
    {
        var ratings = await _dbSet
            .Where(r => r.DoctorId == doctorId && r.IsVerified)
            .Select(r => (double)r.Rating)
            .ToListAsync(cancellationToken);

        return ratings.Count == 0 ? 0 : ratings.Average();
    }

    public async Task<bool> HasReviewForAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken = default)
        => await _dbSet.AnyAsync(r => r.AppointmentId == appointmentId, cancellationToken);

    public async Task<(IReadOnlyList<Review> Items, int Total)> GetPendingByDoctorIdAsync(
        Guid doctorId, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(r => r.Patient)
            .Where(r => r.DoctorId == doctorId && !r.IsVerified);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<(IReadOnlyList<Review> Items, int Total)> GetPendingAsync(
        int page, int pageSize, bool reportedOnly,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(r => r.Patient)
            .Include(r => r.Doctor).ThenInclude(d => d.User)
            .Where(r => !r.IsVerified);

        if (reportedOnly) query = query.Where(r => r.IsReported);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.IsReported)
            .ThenByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
