using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;

namespace DoctorConnect.Domain.Interfaces;

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<IReadOnlyList<Appointment>> GetByPatientIdAsync(
        Guid patientId,
        int page,
        int pageSize,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Appointment>> GetByDoctorIdAsync(
        Guid doctorId,
        DateTime date,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Paginated appointment history for a doctor, looked up by the doctor's
    /// <b>User ID</b> (the JWT sub claim) rather than Doctor.Id.
    /// </summary>
    Task<IReadOnlyList<Appointment>> GetByDoctorUserIdAsync(
        Guid doctorUserId,
        int page,
        int pageSize,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<int> CountByDoctorUserIdAsync(
        Guid doctorUserId,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasConflictAsync(
        Guid doctorId,
        DateTime scheduledAt,
        DateTime endTime,
        Guid? excludeAppointmentId = null,
        CancellationToken cancellationToken = default);

    Task<int> CountByPatientIdAsync(
        Guid patientId,
        AppointmentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<Appointment?> GetWithDetailsAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Appointment>> GetUpcomingReminderableAsync(
        DateTime before,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns Confirmed appointments whose end time has passed by at least
    /// <paramref name="gracePeriodMinutes"/> minutes — candidates for NoShow marking.
    /// </summary>
    Task<IReadOnlyList<Appointment>> GetConfirmedExpiredAsync(
        int gracePeriodMinutes = 30,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns aggregate statistics for a doctor's appointment history.
    /// All counts exclude soft-deleted records (global query filter applies).
    /// Revenue = sum of <c>Fee</c> where <c>IsPaid = true</c>.
    /// </summary>
    Task<(int Total, int Completed, int Pending, int Cancelled, decimal Revenue)> GetDoctorStatisticsAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default);
}
