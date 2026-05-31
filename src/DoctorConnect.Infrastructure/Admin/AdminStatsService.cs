using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Admin;

public sealed class AdminStatsService : IAdminStatsService
{
    private readonly ApplicationDbContext _context;
    private readonly ICacheService        _cache;

    private const string DashboardCacheKey = "admin:stats:dashboard";

    public AdminStatsService(ApplicationDbContext context, ICacheService cache)
    {
        _context = context;
        _cache   = cache;
    }

    public async Task<AdminDashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<AdminDashboardStatsDto>(DashboardCacheKey, cancellationToken);
        if (cached is not null) return cached;

        var now       = DateTime.UtcNow;
        var thisMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var lastMonth = thisMonth.AddMonths(-1);

        // ── Doctor stats ──────────────────────────────────────────────────────────
        var doctorQ = _context.Doctors.IgnoreQueryFilters().Where(d => !d.IsDeleted);

        var totalDoctorsNow  = await doctorQ.CountAsync(cancellationToken);
        var totalDoctorsLast = await doctorQ.CountAsync(d => d.CreatedAt < thisMonth, cancellationToken);
        var verifiedNow      = await doctorQ.CountAsync(d => d.IsVerified, cancellationToken);
        var verifiedLast     = await doctorQ.CountAsync(d => d.IsVerified && d.VerifiedAt < thisMonth, cancellationToken);
        var pendingNow       = await doctorQ.CountAsync(d => !d.IsVerified, cancellationToken);
        var pendingLast      = await doctorQ.CountAsync(d => !d.IsVerified && d.CreatedAt < thisMonth, cancellationToken);

        // ── Patient stats ─────────────────────────────────────────────────────────
        var patientQ = _context.Users.IgnoreQueryFilters()
                           .Where(u => !u.IsDeleted && u.Role == UserRole.Patient);
        var totalPatientsNow  = await patientQ.CountAsync(cancellationToken);
        var totalPatientsLast = await patientQ.CountAsync(u => u.CreatedAt < thisMonth, cancellationToken);

        // ── Appointment stats ─────────────────────────────────────────────────────
        var apptQ         = _context.Appointments.IgnoreQueryFilters().Where(a => !a.IsDeleted);
        var totalApptNow  = await apptQ.CountAsync(cancellationToken);
        var totalApptLast = await apptQ.CountAsync(a => a.CreatedAt < thisMonth, cancellationToken);

        var thisMonthAppts = await apptQ.CountAsync(a => a.CreatedAt >= thisMonth, cancellationToken);
        var lastMonthAppts = await apptQ.CountAsync(a => a.CreatedAt >= lastMonth && a.CreatedAt < thisMonth, cancellationToken);

        // ── Revenue stats ─────────────────────────────────────────────────────────
        var completedQ = apptQ.Where(a => a.Status == AppointmentStatus.Completed && a.Fee.HasValue);
        var revenueThisMonth = await completedQ
            .Where(a => a.CreatedAt >= thisMonth)
            .SumAsync(a => a.Fee!.Value, cancellationToken);
        var revenueLastMonth = await completedQ
            .Where(a => a.CreatedAt >= lastMonth && a.CreatedAt < thisMonth)
            .SumAsync(a => a.Fee!.Value, cancellationToken);

        // ── Rates ─────────────────────────────────────────────────────────────────
        var statusCounts = await apptQ
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var totalForRates = statusCounts.Sum(s => s.Count);
        decimal confirmRate = totalForRates > 0
            ? Math.Round(100m * statusCounts
                .Where(s => s.Status == AppointmentStatus.Confirmed || s.Status == AppointmentStatus.Completed)
                .Sum(s => s.Count) / totalForRates, 1) : 0;
        decimal noShowRate  = totalForRates > 0
            ? Math.Round(100m * statusCounts.Where(s => s.Status == AppointmentStatus.NoShow).Sum(s => s.Count) / totalForRates, 1) : 0;
        decimal cancelRate  = totalForRates > 0
            ? Math.Round(100m * statusCounts.Where(s => s.Status == AppointmentStatus.Cancelled).Sum(s => s.Count) / totalForRates, 1) : 0;

        // ── Sparklines (last 30 days) ─────────────────────────────────────────────
        var thirtyDaysAgo = DateTime.SpecifyKind(now.AddDays(-29).Date, DateTimeKind.Utc);
        var apptOverTime  = await GetAppointmentsOverTimeAsync(thirtyDaysAgo, now, "day", cancellationToken);
        var revOverTime   = await GetRevenueOverTimeAsync(thirtyDaysAgo, now, cancellationToken);
        var topSpecialties = await GetSpecialtyStatsAsync(cancellationToken);
        var topDoctors     = await GetTopDoctorsAsync(cancellationToken);

        var result = new AdminDashboardStatsDto
        {
            TotalDoctors          = MakeCard(totalDoctorsNow,  totalDoctorsLast),
            VerifiedDoctors       = MakeCard(verifiedNow,      verifiedLast),
            PendingDoctors        = MakeCard(pendingNow,       pendingLast),
            TotalPatients         = MakeCard(totalPatientsNow, totalPatientsLast),
            TotalAppointments     = MakeCard(totalApptNow,     totalApptLast),
            AppointmentsThisMonth = MakeCard(thisMonthAppts,   lastMonthAppts),
            RevenueThisMonth      = MakeCard((long)revenueThisMonth, (long)revenueLastMonth),
            ConfirmationRate      = confirmRate,
            NoShowRate            = noShowRate,
            CancellationRate      = cancelRate,
            AppointmentsOverTime  = apptOverTime,
            RevenueOverTime       = revOverTime,
            TopSpecialties        = topSpecialties,
            TopDoctors            = topDoctors,
        };

        await _cache.SetAsync(DashboardCacheKey, result, TimeSpan.FromMinutes(10), cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<DataPoint>> GetAppointmentsOverTimeAsync(
        DateTime from, DateTime to, string groupBy, CancellationToken cancellationToken = default)
    {
        var dates = await _context.Appointments
            .IgnoreQueryFilters()
            .Where(a => !a.IsDeleted && a.CreatedAt >= from && a.CreatedAt <= to)
            .Select(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        return groupBy == "month"
            ? GroupByMonth(dates, from, to, d => dates.Count(x => x.Year == d.Year && x.Month == d.Month))
            : GroupByDay(dates, from, to,   d => dates.Count(x => x.Date == d));
    }

    public async Task<IReadOnlyList<DataPoint>> GetRevenueOverTimeAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var appts = await _context.Appointments
            .IgnoreQueryFilters()
            .Where(a => !a.IsDeleted && a.Status == AppointmentStatus.Completed && a.Fee.HasValue && a.CreatedAt >= from && a.CreatedAt <= to)
            .Select(a => new { a.CreatedAt, Fee = a.Fee!.Value })
            .ToListAsync(cancellationToken);

        var dates = appts.Select(a => a.CreatedAt).ToList();
        return GroupByDay(dates, from, to,
            d => appts.Where(a => a.CreatedAt.Date == d).Sum(a => a.Fee));
    }

    public async Task<IReadOnlyList<SpecialtyStatDto>> GetSpecialtyStatsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Appointments
            .IgnoreQueryFilters()
            .Where(a => !a.IsDeleted)
            .Join(_context.Doctors.IgnoreQueryFilters().Where(d => !d.IsDeleted),
                  a => a.DoctorId, d => d.Id,
                  (a, d) => new { a, d })
            .Join(_context.Specialties,
                  x => x.d.SpecialtyId, s => s.Id,
                  (x, s) => new { x.a, x.d, s })
            .GroupBy(x => x.s.NameFr)
            .Select(g => new SpecialtyStatDto
            {
                SpecialtyName    = g.Key,
                AppointmentCount = g.Count(),
                AverageFee       = g.Average(x => x.a.Fee ?? x.d.ConsultationFee),
            })
            .OrderByDescending(s => s.AppointmentCount)
            .Take(5)
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<DoctorRankDto>> GetTopDoctorsAsync(CancellationToken cancellationToken)
    {
        return await _context.Doctors
            .IgnoreQueryFilters()
            .Where(d => !d.IsDeleted && d.IsVerified)
            .Select(d => new DoctorRankDto
            {
                DoctorId         = d.Id,
                FullName         = d.User.FirstName + " " + d.User.LastName,
                Specialty        = d.Specialty.NameFr,
                AverageRating    = d.Rating,
                AppointmentCount = d.Appointments.Count(a => !a.IsDeleted),
                Revenue          = d.Appointments
                    .Where(a => !a.IsDeleted && a.Status == AppointmentStatus.Completed && a.Fee.HasValue)
                    .Sum(a => (decimal?)a.Fee ?? 0m),
            })
            .OrderByDescending(d => d.AppointmentCount)
            .Take(5)
            .ToListAsync(cancellationToken);
    }

    private static StatCard MakeCard(long current, long previous)
    {
        var change = current - previous;
        var pct    = previous == 0 ? 0m : Math.Round(100m * change / previous, 1);
        return new StatCard { Value = current, Change = change, ChangePercent = pct };
    }

    private static IReadOnlyList<DataPoint> GroupByDay(
        List<DateTime> dates, DateTime from, DateTime to, Func<DateTime, decimal> valueFor)
    {
        var points = new List<DataPoint>();
        for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
            points.Add(new DataPoint { Label = d.ToString("dd MMM"), Value = valueFor(d) });
        return points;
    }

    private static IReadOnlyList<DataPoint> GroupByMonth(
        List<DateTime> dates, DateTime from, DateTime to, Func<DateTime, decimal> valueFor)
    {
        var points = new List<DataPoint>();
        var cur = new DateTime(from.Year, from.Month, 1);
        while (cur <= to)
        {
            points.Add(new DataPoint { Label = cur.ToString("MMM yyyy"), Value = valueFor(cur) });
            cur = cur.AddMonths(1);
        }
        return points;
    }
}
