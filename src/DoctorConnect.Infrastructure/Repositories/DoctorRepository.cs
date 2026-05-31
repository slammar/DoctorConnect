using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class DoctorRepository : GenericRepository<Doctor>, IDoctorRepository
{
    public DoctorRepository(ApplicationDbContext context) : base(context) { }

    public async Task<(IReadOnlyList<Doctor> Items, int TotalCount)> SearchAsync(
        string? searchTerm,
        Guid? specialtyId,
        string? city,
        DateOnly? date,
        double? minRating,
        double? latitude,
        double? longitude,
        DoctorSortBy sortBy,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Where(d => d.IsAvailable && d.IsVerified);

        // ── Text search ──────────────────────────────────────────────────────
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(d =>
                (d.User.FirstName + " " + d.User.LastName).ToLower().Contains(term) ||
                (d.ClinicName != null && d.ClinicName.ToLower().Contains(term)));
        }

        // ── Specialty — uses IX_Doctors_SpecialtyId ──────────────────────────
        if (specialtyId.HasValue)
            query = query.Where(d => d.SpecialtyId == specialtyId.Value);

        // ── City — Latin1_General_CI_AI collation handles case/accent ────────
        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(d => d.City == city.Trim());

        // ── MinRating — applied in SQL (not in-memory) ───────────────────────
        if (minRating.HasValue)
            query = query.Where(d => (double)d.Rating >= minRating.Value);

        // ── Date availability filter ─────────────────────────────────────────
        // A doctor is considered available on a date if:
        //  1. They have an active DoctorAvailability window for that day of week
        //  2. They are NOT fully blocked for the entire calendar day
        if (date.HasValue)
        {
            var dayOfWeek = date.Value.DayOfWeek;
            var dayStart  = date.Value.ToDateTime(TimeOnly.MinValue);
            var dayEnd    = date.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var blockedSet = _context.Set<BlockedTime>();

            query = query.Where(d =>
                d.Availabilities.Any(a => a.DayOfWeek == dayOfWeek && a.IsActive)
                && !blockedSet.Any(bt =>
                    bt.DoctorId == d.Id
                    && bt.StartUtc <= dayStart
                    && bt.EndUtc   >= dayEnd));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // ── Sort ─────────────────────────────────────────────────────────────
        // Distance uses the Equirectangular approximation (fast, accurate within ~200 km).
        // Doctors with missing coordinates fall back to the same distance as (0,0).
        const double deg2km = 111.32;
        const double deg2rad = 0.017453292519943295; // Math.PI / 180

        var items = await (sortBy switch
        {
            DoctorSortBy.Fee =>
                query
                    .OrderBy(d => d.ConsultationFee)
                    .ThenByDescending(d => d.Rating),

            DoctorSortBy.Distance when latitude.HasValue && longitude.HasValue =>
                query.OrderBy(d =>
                    Math.Sqrt(
                        Math.Pow(((d.Latitude  ?? 0.0) - latitude.Value)  * deg2km, 2) +
                        Math.Pow(((d.Longitude ?? 0.0) - longitude.Value) * deg2km
                                 * Math.Cos(latitude.Value * deg2rad), 2)))
                .ThenByDescending(d => d.Rating),

            _ => // Rating (default) — uses IX_Doctors_IsVerified_IsAvailable_SubscriptionTier
                query
                    .OrderByDescending(d => d.Rating)
                    .ThenByDescending(d => d.TotalReviews),
        })
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Doctor?> GetWithUserAsync(Guid doctorId, CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken);

    public async Task<bool> IsLicenseNumberTakenAsync(string licenseNumber, CancellationToken cancellationToken = default)
        => await _dbSet.AnyAsync(d => d.LicenseNumber == licenseNumber, cancellationToken);

    public async Task<Doctor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _dbSet
            .AsTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .FirstOrDefaultAsync(d => d.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<BlockedTime>> GetBlockedTimesAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default)
        => await _context.Set<BlockedTime>()
            .AsNoTracking()
            .Where(bt => bt.DoctorId == doctorId)
            .OrderBy(bt => bt.StartUtc)
            .ToListAsync(cancellationToken);

    public async Task<bool> DeleteBlockedTimeAsync(
        Guid doctorId,
        Guid blockedTimeId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.Set<BlockedTime>()
            .AsTracking()
            .FirstOrDefaultAsync(
                bt => bt.Id == blockedTimeId && bt.DoctorId == doctorId,
                cancellationToken);

        if (entity is null) return false;

        _context.Set<BlockedTime>().Remove(entity);
        return true;
    }

    public async Task<(IReadOnlyList<Doctor> Items, int TotalCount)> GetPendingAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Where(d => !d.IsVerified && d.User.IsActive)
            .OrderBy(d => d.CreatedAt);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
