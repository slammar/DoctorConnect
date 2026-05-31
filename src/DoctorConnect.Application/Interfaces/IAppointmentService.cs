using DoctorConnect.Application.DTOs.Appointments;
using DoctorConnect.Application.DTOs.Common;

namespace DoctorConnect.Application.Interfaces;

public interface IAppointmentService
{
    Task<AppointmentDetailDto> CreateAsync(
        Guid patientUserId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailDto> GetByIdAsync(
        Guid appointmentId,
        Guid requestingUserId,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<AppointmentSummaryDto>> GetPatientAppointmentsAsync(
        Guid patientUserId,
        GetAppointmentsQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Paginated appointment list for the authenticated doctor (looked up by their User ID).
    /// Mirror of <see cref="GetPatientAppointmentsAsync"/> for the Doctor role.
    /// </summary>
    Task<PagedResultDto<AppointmentSummaryDto>> GetDoctorAppointmentsAsync(
        Guid doctorUserId,
        GetAppointmentsQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AppointmentDetailDto>> GetDoctorDailyScheduleAsync(
        Guid doctorId,
        DateTime date,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailDto> UpdateAsync(
        Guid appointmentId,
        Guid requestingUserId,
        UpdateAppointmentRequest request,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailDto> ConfirmAsync(
        Guid appointmentId,
        Guid doctorUserId,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailDto> CancelAsync(
        Guid appointmentId,
        Guid requestingUserId,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailDto> CompleteAsync(
        Guid appointmentId,
        Guid doctorUserId,
        string? notes,
        CancellationToken cancellationToken = default);

    Task<AppointmentDetailDto> RescheduleAsync(
        Guid appointmentId,
        Guid requestingUserId,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Get paginated appointments by Doctor entity ID (not UserId).</summary>
    Task<PagedResultDto<AppointmentSummaryDto>> GetByDoctorEntityIdAsync(
        Guid doctorId,
        GetAppointmentsQuery query,
        CancellationToken cancellationToken = default);
}
