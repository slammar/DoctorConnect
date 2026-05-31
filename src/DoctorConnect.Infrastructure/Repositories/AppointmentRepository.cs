using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class AppointmentRepository : GenericRepository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Appointment>> GetByPatientIdAsync(
        Guid patientId,
        int page,
        int pageSize,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .Where(a => a.PatientId == patientId);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Appointment>> GetByDoctorIdAsync(
        Guid doctorId,
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var appointmentDate = DateOnly.FromDateTime(date);

        return await _dbSet
            .AsNoTracking()
            .Include(a => a.Patient).ThenInclude(u => u.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Where(a => a.DoctorId == doctorId
                     && a.AppointmentDate == appointmentDate
                     && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasConflictAsync(
        Guid doctorId,
        DateTime scheduledAt,
        DateTime endTime,
        Guid? excludeAppointmentId = null,
        CancellationToken cancellationToken = default)
    {
        // Appointments are single-day — compare date + time separately
        var schedDate = DateOnly.FromDateTime(scheduledAt);
        var schedTime = TimeOnly.FromDateTime(scheduledAt);
        var endTimeOnly = TimeOnly.FromDateTime(endTime);

        var query = _dbSet.Where(a =>
            a.DoctorId == doctorId
            && a.AppointmentDate == schedDate
            && a.Status != AppointmentStatus.Cancelled
            && a.Status != AppointmentStatus.NoShow
            && a.StartTime < endTimeOnly
            && a.EndTime > schedTime);

        if (excludeAppointmentId.HasValue)
            query = query.Where(a => a.Id != excludeAppointmentId.Value);

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<int> CountByPatientIdAsync(
        Guid patientId,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(a => a.PatientId == patientId);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query.CountAsync(cancellationToken);
    }

    // Filters by Doctor.UserId (the JWT sub) — avoids an extra Doctor lookup in the service layer
    public async Task<IReadOnlyList<Appointment>> GetByDoctorUserIdAsync(
        Guid doctorUserId,
        int page,
        int pageSize,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .Where(a => a.Doctor.UserId == doctorUserId);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByDoctorUserIdAsync(
        Guid doctorUserId,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(a => a.Doctor.UserId == doctorUserId);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query.CountAsync(cancellationToken);
    }

    public async Task<Appointment?> GetWithDetailsAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(a => a.Patient).ThenInclude(u => u.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);

    public async Task<(int Total, int Completed, int Pending, int Cancelled, decimal Revenue)> GetDoctorStatisticsAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default)
    {
        // One round-trip: project to scalars, then aggregate in memory.
        // EF Core can't translate GroupBy aggregates cleanly for all providers, so we
        // pull only the minimal columns and aggregate locally.
        var rows = await _dbSet
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId)
            .Select(a => new { a.Status, Paid = a.IsPaid, Fee = a.Fee ?? 0m })
            .ToListAsync(cancellationToken);

        return (
            Total:     rows.Count,
            Completed: rows.Count(r => r.Status == AppointmentStatus.Completed),
            Pending:   rows.Count(r => r.Status == AppointmentStatus.Pending
                                    || r.Status == AppointmentStatus.Confirmed),
            Cancelled: rows.Count(r => r.Status == AppointmentStatus.Cancelled
                                    || r.Status == AppointmentStatus.NoShow),
            Revenue:   rows.Where(r => r.Paid).Sum(r => r.Fee)
        );
    }

    public async Task<IReadOnlyList<Appointment>> GetConfirmedExpiredAsync(
        int gracePeriodMinutes = 30,
        CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-gracePeriodMinutes);
        var cutoffDate = DateOnly.FromDateTime(cutoff);
        var cutoffTime = TimeOnly.FromDateTime(cutoff);

        return await _dbSet
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Where(a =>
                a.Status == AppointmentStatus.Confirmed
                && (a.AppointmentDate < cutoffDate
                    || (a.AppointmentDate == cutoffDate && a.EndTime <= cutoffTime)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Appointment>> GetUpcomingReminderableAsync(
        DateTime before,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var nowDate = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);
        var beforeDate = DateOnly.FromDateTime(before);
        var beforeTime = TimeOnly.FromDateTime(before);

        return await _dbSet
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Where(a =>
                a.Status == AppointmentStatus.Confirmed
                && (a.AppointmentDate < beforeDate
                    || (a.AppointmentDate == beforeDate && a.StartTime <= beforeTime))
                && (a.AppointmentDate > nowDate
                    || (a.AppointmentDate == nowDate && a.StartTime > nowTime))
                && a.ReminderSentAt == null)
            .ToListAsync(cancellationToken);
    }
}
