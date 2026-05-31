using DoctorConnect.Application.DTOs.Appointments;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using DoctorConnect.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoctorConnect.Application.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IUnitOfWork _uow;
    private readonly ICacheService _cache;
    private readonly INotificationService _notification;
    private readonly ILogger<AppointmentService> _logger;

    // Cache key templates
    private const string PatientAppointmentsCacheKey = "patient:{0}:appointments:p{1}:s{2}:st{3}";
    private const string DoctorAppointmentsCacheKey  = "doctor:{0}:appointments:p{1}:s{2}:st{3}";
    private const string AppointmentDetailCacheKey   = "appointment:{0}";
    private const string DoctorScheduleCacheKey      = "doctor:{0}:schedule:{1}";

    public AppointmentService(
        IUnitOfWork uow,
        ICacheService cache,
        INotificationService notification,
        ILogger<AppointmentService> logger)
    {
        _uow          = uow;
        _cache        = cache;
        _notification = notification;
        _logger       = logger;
    }

    // ── Create ────────────────────────────────────────────────────────────────

    public async Task<AppointmentDetailDto> CreateAsync(
        Guid patientUserId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate future date (Tunisia timezone UTC+1)
        if (request.ScheduledAt <= DateTime.UtcNow.AddMinutes(30))
            throw new BusinessRuleException("Appointment must be scheduled at least 30 minutes in the future.");

        // 2. Load and validate patient
        var patient = await _uow.Patients.FirstOrDefaultAsync(
            p => p.UserId == patientUserId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientUserId);

        // 3. Load and validate doctor
        var doctor = await _uow.Doctors.GetWithUserAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", request.DoctorId);

        if (!doctor.IsAvailable)
            throw new BusinessRuleException("This doctor is currently not accepting appointments.");

        // 4. Validate doctor availability schedule
        var scheduledDay  = request.ScheduledAt.DayOfWeek;
        var scheduledTime = TimeOnly.FromDateTime(request.ScheduledAt);

        var hasAvailabilitySlot = doctor.Availabilities.Any(a =>
            a.IsActive &&
            a.DayOfWeek == scheduledDay &&
            scheduledTime >= a.StartTime &&
            scheduledTime < a.EndTime);

        if (!hasAvailabilitySlot)
            throw new BusinessRuleException("The selected time slot is outside the doctor's working hours.");

        // 5. Calculate end time based on doctor's consultation duration
        var endTime = request.ScheduledAt.AddMinutes(doctor.ConsultationDurationMinutes);

        // 6. Check for scheduling conflicts (optimistic concurrency safe)
        var hasConflict = await _uow.Appointments.HasConflictAsync(
            request.DoctorId, request.ScheduledAt, endTime,
            cancellationToken: cancellationToken);

        if (hasConflict)
            throw new ConflictException("This time slot is already booked. Please choose a different time.");

        // 7. Create appointment within a retry-safe transaction
        Appointment? appointment = null;

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            appointment = new Appointment
            {
                PatientId       = patient.UserId,  // FK → Users.UserId
                DoctorId        = request.DoctorId,
                AppointmentDate = DateOnly.FromDateTime(request.ScheduledAt),
                StartTime       = TimeOnly.FromDateTime(request.ScheduledAt),
                EndTime         = TimeOnly.FromDateTime(endTime),
                ReasonForVisit  = request.Reason,
                IsFirstVisit    = request.IsFirstVisit,
                IsVirtual       = request.IsVirtual,
                Status          = AppointmentStatus.Pending,
                Fee             = doctor.ConsultationFee,
                CreatedBy       = patientUserId.ToString()
            };

            await _uow.Appointments.AddAsync(appointment, ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Appointment {AppointmentId} created for patient {PatientId} with doctor {DoctorId} at {ScheduledAt}",
            appointment!.Id, patient.Id, request.DoctorId, request.ScheduledAt);

        // 8. Invalidate relevant caches
        await InvalidatePatientCacheAsync(patient.Id);
        await InvalidateDoctorScheduleCacheAsync(request.DoctorId, request.ScheduledAt.Date);
        await InvalidateSlotsForDateAsync(request.DoctorId, DateOnly.FromDateTime(request.ScheduledAt));

        // 9. Reload with full navigation for response
        var created = await _uow.Appointments.GetWithDetailsAsync(appointment!.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload created appointment.");

        // 10. Fire appointment-created notification (non-blocking)
        try { await _notification.NotifyAppointmentCreatedAsync(created.Id, cancellationToken); }
        catch (Exception ex) { _logger.LogWarning(ex, "Notification failed for created appointment {Id}.", created.Id); }

        return MapToDetailDto(created);
    }

    // ── Get by ID ─────────────────────────────────────────────────────────────

    public async Task<AppointmentDetailDto> GetByIdAsync(
        Guid appointmentId,
        Guid requestingUserId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = string.Format(AppointmentDetailCacheKey, appointmentId);
        var cached = await _cache.GetAsync<AppointmentDetailDto>(cacheKey, cancellationToken);
        if (cached is not null) return cached;

        var appointment = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken)
            ?? throw new NotFoundException("Appointment", appointmentId);

        // Authorization: only patient or doctor of this appointment, or admin
        EnsureAccessAllowed(appointment, requestingUserId);

        var dto = MapToDetailDto(appointment);
        await _cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(5), cancellationToken);
        return dto;
    }

    // ── Patient's appointments ────────────────────────────────────────────────

    public async Task<PagedResultDto<AppointmentSummaryDto>> GetPatientAppointmentsAsync(
        Guid patientUserId,
        GetAppointmentsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page     = query.GetValidatedPage();
        var pageSize = query.GetValidatedPageSize();

        var cacheKey = string.Format(PatientAppointmentsCacheKey,
            patientUserId, page, pageSize, query.Status?.ToString() ?? "all");

        var cached = await _cache.GetAsync<PagedResultDto<AppointmentSummaryDto>>(cacheKey, cancellationToken);
        if (cached is not null) return cached;

        var patient = await _uow.Patients.FirstOrDefaultAsync(
            p => p.UserId == patientUserId, cancellationToken)
            ?? throw new NotFoundException("Patient", patientUserId);

        var items = await _uow.Appointments.GetByPatientIdAsync(
            patient.UserId, page, pageSize, query.Status, cancellationToken);

        var totalCount = await _uow.Appointments.CountByPatientIdAsync(
            patient.UserId, query.Status, cancellationToken);

        var result = PagedResultDto<AppointmentSummaryDto>.Create(
            items.Select(MapToSummaryDto).ToList(),
            totalCount, page, pageSize);

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(3), cancellationToken);
        return result;
    }

    // ── Doctor's paginated appointment history (for GET /appointments/my) ────────

    public async Task<PagedResultDto<AppointmentSummaryDto>> GetDoctorAppointmentsAsync(
        Guid doctorUserId,
        GetAppointmentsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page     = query.GetValidatedPage();
        var pageSize = query.GetValidatedPageSize();

        var cacheKey = string.Format(DoctorAppointmentsCacheKey,
            doctorUserId, page, pageSize, query.Status?.ToString() ?? "all");

        var cached = await _cache.GetAsync<PagedResultDto<AppointmentSummaryDto>>(cacheKey, cancellationToken);
        if (cached is not null) return cached;

        var items = await _uow.Appointments.GetByDoctorUserIdAsync(
            doctorUserId, page, pageSize, query.Status, cancellationToken);

        var totalCount = await _uow.Appointments.CountByDoctorUserIdAsync(
            doctorUserId, query.Status, cancellationToken);

        var result = PagedResultDto<AppointmentSummaryDto>.Create(
            items.Select(MapToSummaryDto).ToList(),
            totalCount, page, pageSize);

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(2), cancellationToken);
        return result;
    }

    // ── Doctor's daily schedule ───────────────────────────────────────────────

    public async Task<IReadOnlyList<AppointmentDetailDto>> GetDoctorDailyScheduleAsync(
        Guid doctorId,
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = string.Format(DoctorScheduleCacheKey, doctorId, date.ToString("yyyy-MM-dd"));
        var cached = await _cache.GetAsync<List<AppointmentDetailDto>>(cacheKey, cancellationToken);
        if (cached is not null) return cached;

        var appointments = await _uow.Appointments.GetByDoctorIdAsync(doctorId, date, cancellationToken);
        var dtos = appointments.Select(MapToDetailDto).ToList();

        await _cache.SetAsync(cacheKey, dtos, TimeSpan.FromMinutes(2), cancellationToken);
        return dtos;
    }

    // ── Update ────────────────────────────────────────────────────────────────

    public async Task<AppointmentDetailDto> UpdateAsync(
        Guid appointmentId,
        Guid requestingUserId,
        UpdateAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken)
            ?? throw new NotFoundException("Appointment", appointmentId);

        EnsureAccessAllowed(appointment, requestingUserId);

        if (appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Completed)
            throw new BusinessRuleException($"Cannot update an appointment with status '{appointment.Status}'.");

        if (request.ScheduledAt.HasValue)
        {
            if (request.ScheduledAt.Value <= DateTime.UtcNow.AddMinutes(30))
                throw new BusinessRuleException("New appointment time must be at least 30 minutes in the future.");

            var doctor = await _uow.Doctors.GetWithUserAsync(appointment.DoctorId, cancellationToken)!;
            var endTime = request.ScheduledAt.Value.AddMinutes(doctor!.ConsultationDurationMinutes);

            var hasConflict = await _uow.Appointments.HasConflictAsync(
                appointment.DoctorId, request.ScheduledAt.Value, endTime,
                excludeAppointmentId: appointmentId, cancellationToken: cancellationToken);

            if (hasConflict)
                throw new ConflictException("The new time slot is already booked.");

            // Invalidate old and new date caches
            await InvalidateDoctorScheduleCacheAsync(appointment.DoctorId,
                appointment.AppointmentDate.ToDateTime(TimeOnly.MinValue));
            await InvalidateDoctorScheduleCacheAsync(appointment.DoctorId, request.ScheduledAt.Value.Date);
            await InvalidateSlotsForDateAsync(appointment.DoctorId, appointment.AppointmentDate);
            await InvalidateSlotsForDateAsync(appointment.DoctorId, DateOnly.FromDateTime(request.ScheduledAt.Value));

            appointment.AppointmentDate = DateOnly.FromDateTime(request.ScheduledAt.Value);
            appointment.StartTime       = TimeOnly.FromDateTime(request.ScheduledAt.Value);
            appointment.EndTime         = TimeOnly.FromDateTime(endTime);
            appointment.Status          = AppointmentStatus.Rescheduled;
        }

        if (request.Reason is not null)   appointment.ReasonForVisit = request.Reason;
        if (request.Notes is not null)    appointment.Notes           = request.Notes;
        if (request.IsVirtual.HasValue)   appointment.IsVirtual       = request.IsVirtual.Value;

        appointment.UpdatedBy = requestingUserId.ToString();
        _uow.Appointments.Update(appointment);
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidateAppointmentCacheAsync(appointmentId);
        await InvalidatePatientCacheAsync(appointment.PatientId);

        return MapToDetailDto(appointment);
    }

    // ── Confirm ───────────────────────────────────────────────────────────────

    public async Task<AppointmentDetailDto> ConfirmAsync(
        Guid appointmentId,
        Guid doctorUserId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken)
            ?? throw new NotFoundException("Appointment", appointmentId);

        if (appointment.Doctor.UserId != doctorUserId)
            throw new ForbiddenException("Only the assigned doctor can confirm this appointment.");

        if (appointment.Status != AppointmentStatus.Pending)
            throw new BusinessRuleException($"Only pending appointments can be confirmed. Current status: {appointment.Status}.");

        appointment.Status      = AppointmentStatus.Confirmed;
        appointment.ConfirmedAt = DateTime.UtcNow;
        appointment.UpdatedBy   = doctorUserId.ToString();

        _uow.Appointments.Update(appointment);
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidateAppointmentCacheAsync(appointmentId);
        await InvalidatePatientCacheAsync(appointment.PatientId);
        await InvalidateDoctorScheduleCacheAsync(appointment.DoctorId,
            appointment.AppointmentDate.ToDateTime(TimeOnly.MinValue));

        _logger.LogInformation("Appointment {AppointmentId} confirmed by doctor {DoctorUserId}", appointmentId, doctorUserId);

        try { await _notification.NotifyAppointmentConfirmedAsync(appointmentId, cancellationToken); }
        catch (Exception ex) { _logger.LogWarning(ex, "Notification failed for confirmed appointment {Id}.", appointmentId); }

        return MapToDetailDto(appointment);
    }

    // ── Cancel ────────────────────────────────────────────────────────────────

    public async Task<AppointmentDetailDto> CancelAsync(
        Guid appointmentId,
        Guid requestingUserId,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken)
            ?? throw new NotFoundException("Appointment", appointmentId);

        EnsureAccessAllowed(appointment, requestingUserId);

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            throw new BusinessRuleException($"Cannot cancel an appointment with status '{appointment.Status}'.");

        // Business rule: no same-day cancellation (< 2h before)
        var scheduledDateTime = new DateTime(appointment.AppointmentDate, appointment.StartTime, DateTimeKind.Utc);
        if (scheduledDateTime < DateTime.UtcNow.AddHours(2))
            throw new BusinessRuleException("Appointments cannot be cancelled less than 2 hours before the scheduled time.");

        appointment.Status             = AppointmentStatus.Cancelled;
        appointment.CancellationReason = request.Reason;
        appointment.CancelledAt        = DateTime.UtcNow;
        appointment.UpdatedBy          = requestingUserId.ToString();

        _uow.Appointments.Update(appointment);
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidateAppointmentCacheAsync(appointmentId);
        await InvalidatePatientCacheAsync(appointment.PatientId);
        await InvalidateDoctorScheduleCacheAsync(appointment.DoctorId,
            appointment.AppointmentDate.ToDateTime(TimeOnly.MinValue));
        await InvalidateSlotsForDateAsync(appointment.DoctorId, appointment.AppointmentDate);

        _logger.LogInformation(
            "Appointment {AppointmentId} cancelled by user {UserId}. Reason: {Reason}",
            appointmentId, requestingUserId, request.Reason);

        try { await _notification.NotifyAppointmentCancelledAsync(appointmentId, cancellationToken); }
        catch (Exception ex) { _logger.LogWarning(ex, "Notification failed for cancelled appointment {Id}.", appointmentId); }

        return MapToDetailDto(appointment);
    }

    // ── Complete ──────────────────────────────────────────────────────────────

    public async Task<AppointmentDetailDto> CompleteAsync(
        Guid appointmentId,
        Guid doctorUserId,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken)
            ?? throw new NotFoundException("Appointment", appointmentId);

        if (appointment.Doctor.UserId != doctorUserId)
            throw new ForbiddenException("Only the assigned doctor can complete this appointment.");

        if (appointment.Status != AppointmentStatus.Confirmed)
            throw new BusinessRuleException("Only confirmed appointments can be marked as completed.");

        appointment.Status    = AppointmentStatus.Completed;
        appointment.Notes     = notes;
        appointment.UpdatedBy = doctorUserId.ToString();

        _uow.Appointments.Update(appointment);
        await _uow.SaveChangesAsync(cancellationToken);

        await InvalidateAppointmentCacheAsync(appointmentId);
        await InvalidatePatientCacheAsync(appointment.PatientId);

        try { await _notification.NotifyAppointmentCompletedAsync(appointmentId, cancellationToken); }
        catch (Exception ex) { _logger.LogWarning(ex, "Notification failed for completed appointment {Id}.", appointmentId); }

        return MapToDetailDto(appointment);
    }

    // ── Reschedule ────────────────────────────────────────────────────────────

    public async Task<AppointmentDetailDto> RescheduleAsync(
        Guid appointmentId,
        Guid requestingUserId,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.NewScheduledAt <= DateTime.UtcNow.AddMinutes(30))
            throw new BusinessRuleException("Appointment must be at least 30 minutes in the future.");

        var appointment = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken)
            ?? throw new NotFoundException("Appointment", appointmentId);

        EnsureAccessAllowed(appointment, requestingUserId);

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.NoShow)
            throw new BusinessRuleException("Cannot reschedule a completed or no-show appointment.");

        var endTime = request.NewScheduledAt.AddMinutes(appointment.Doctor.ConsultationDurationMinutes);

        var hasConflict = await _uow.Appointments.HasConflictAsync(
            appointment.DoctorId, request.NewScheduledAt, endTime,
            excludeAppointmentId: appointmentId,
            cancellationToken: cancellationToken);

        if (hasConflict)
            throw new ConflictException("The requested time slot is already booked.");

        appointment.AppointmentDate = DateOnly.FromDateTime(request.NewScheduledAt);
        appointment.StartTime       = TimeOnly.FromDateTime(request.NewScheduledAt);
        appointment.EndTime         = TimeOnly.FromDateTime(endTime);
        appointment.Status          = AppointmentStatus.Rescheduled;
        if (request.Reason != null) appointment.ReasonForVisit = request.Reason;

        _uow.Appointments.Update(appointment);
        await _uow.SaveChangesAsync(cancellationToken);
        await InvalidateAppointmentCacheAsync(appointmentId);
        await InvalidateSlotsForDateAsync(appointment.DoctorId, DateOnly.FromDateTime(request.NewScheduledAt));
        await InvalidateSlotsForDateAsync(appointment.DoctorId, appointment.AppointmentDate);

        var updated = await _uow.Appointments.GetWithDetailsAsync(appointmentId, cancellationToken)!;

        try { await _notification.NotifyAppointmentRescheduledAsync(appointmentId, cancellationToken); }
        catch (Exception ex) { _logger.LogWarning(ex, "Notification failed for rescheduled appointment {Id}.", appointmentId); }

        return MapToDetailDto(updated!);
    }

    // ── Get by Doctor entity ID ───────────────────────────────────────────────

    public async Task<PagedResultDto<AppointmentSummaryDto>> GetByDoctorEntityIdAsync(
        Guid doctorId,
        GetAppointmentsQuery query,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _uow.Doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("Doctor", doctorId);

        return await GetDoctorAppointmentsAsync(doctor.UserId, query, cancellationToken);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static void EnsureAccessAllowed(Appointment appointment, Guid requestingUserId)
    {
        // PatientId on Appointment is Users.UserId (direct FK to Users table)
        var isPatient = appointment.PatientId == requestingUserId;
        var isDoctor  = appointment.Doctor.UserId == requestingUserId;

        if (!isPatient && !isDoctor)
            throw new ForbiddenException("You do not have access to this appointment.");
    }

    private static AppointmentDetailDto MapToDetailDto(Appointment a) => new()
    {
        Id                 = a.Id,
        ScheduledAt        = new DateTime(a.AppointmentDate, a.StartTime, DateTimeKind.Utc),
        EndTime            = new DateTime(a.AppointmentDate, a.EndTime, DateTimeKind.Utc),
        Status             = a.Status,
        IsVirtual          = a.IsVirtual,
        Reason             = a.ReasonForVisit,
        Notes              = a.Notes,
        CancellationReason = a.CancellationReason,
        IsPaid             = a.IsPaid,
        IsFirstVisit       = a.IsFirstVisit,
        MeetingLink        = a.MeetingLink,
        Fee                = a.Fee,
        ConfirmedAt        = a.ConfirmedAt,
        CancelledAt        = a.CancelledAt,
        Doctor = new DoctorSummaryDto
        {
            Id                = a.Doctor.Id,
            FullName          = a.Doctor.User?.FullName ?? string.Empty,
            Speciality        = a.Doctor.Specialty?.NameFr ?? a.Doctor.Specialty?.Code ?? string.Empty,
            ClinicName        = a.Doctor.ClinicName,
            City              = a.Doctor.City,
            ProfilePictureUrl = a.Doctor.User?.ProfilePictureUrl,
            AverageRating     = (double)a.Doctor.Rating
        },
        Patient = new PatientSummaryDto
        {
            Id                = a.PatientId,
            FullName          = a.Patient?.FullName ?? string.Empty,
            PhoneNumber       = a.Patient?.PhoneNumber,
            Email             = a.Patient?.Email,
            Gender            = a.Patient?.Gender,
            DateOfBirth       = a.Patient?.DateOfBirth,
            BloodType         = a.Patient?.Patient?.BloodType,
            Allergies         = a.Patient?.Patient?.Allergies,
            ChronicConditions = a.Patient?.Patient?.ChronicConditions
        }
    };

    private static AppointmentSummaryDto MapToSummaryDto(Appointment a) => new()
    {
        Id          = a.Id,
        ScheduledAt = new DateTime(a.AppointmentDate, a.StartTime, DateTimeKind.Utc),
        EndTime     = new DateTime(a.AppointmentDate, a.EndTime, DateTimeKind.Utc),
        Status      = a.Status,
        IsVirtual   = a.IsVirtual,
        Reason      = a.ReasonForVisit,
        Fee         = a.Fee,
        Doctor = new DoctorSummaryDto
        {
            Id                = a.Doctor.Id,
            FullName          = a.Doctor.User?.FullName ?? string.Empty,
            Speciality        = a.Doctor.Specialty?.NameFr ?? a.Doctor.Specialty?.Code ?? string.Empty,
            ClinicName        = a.Doctor.ClinicName,
            City              = a.Doctor.City,
            ProfilePictureUrl = a.Doctor.User?.ProfilePictureUrl,
            AverageRating     = (double)a.Doctor.Rating
        }
    };

    private async Task InvalidateAppointmentCacheAsync(Guid appointmentId)
        => await _cache.RemoveAsync(string.Format(AppointmentDetailCacheKey, appointmentId));

    private async Task InvalidatePatientCacheAsync(Guid patientId)
        => await _cache.RemoveByPrefixAsync($"patient:{patientId}:appointments");

    private async Task InvalidateDoctorScheduleCacheAsync(Guid doctorId, DateTime date)
        => await _cache.RemoveAsync(string.Format(DoctorScheduleCacheKey, doctorId, date.ToString("yyyy-MM-dd")));

    private async Task InvalidateSlotsForDateAsync(Guid doctorId, DateOnly date)
        => await _cache.RemoveAsync(DoctorService.SlotsCacheKey(doctorId, date));
}
