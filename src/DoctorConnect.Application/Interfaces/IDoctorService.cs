using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Doctors;

namespace DoctorConnect.Application.Interfaces;

public interface IDoctorService
{
    // ── Public (unauthenticated) ──────────────────────────────────────────────

    Task<PagedResultDto<DoctorSummaryDto>> SearchAsync(
        SearchDoctorsQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the full public profile + today's available slots.</summary>
    Task<DoctorDetailDto> GetByIdAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SpecialtyDto>> GetSpecialtiesAsync(
        CancellationToken cancellationToken = default);

    Task<HomeStatsDto> GetHomeStatsAsync(CancellationToken cancellationToken = default);

    // ── Doctor-only (requires ownership) ─────────────────────────────────────

    /// <summary>
    /// Updates the doctor's own profile. Only non-null fields in the request are applied.
    /// Throws <see cref="Domain.Exceptions.UnauthorizedException"/> when <paramref name="requestingUserId"/>
    /// does not own the target doctor profile.
    /// </summary>
    Task<DoctorDetailDto> UpdateProfileAsync(
        Guid doctorId,
        Guid requestingUserId,
        UpdateDoctorRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns aggregate appointment and revenue statistics for the doctor.
    /// Only accessible by the doctor who owns the profile.
    /// </summary>
    Task<DoctorStatisticsDto> GetStatisticsAsync(
        Guid doctorId,
        Guid requestingUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Blocks a date/time range (vacation, emergency, etc.).
    /// Slots within the range will appear as unavailable to patients.
    /// </summary>
    Task<BlockedTimeDto> AddBlockedTimeAsync(
        Guid doctorId,
        Guid requestingUserId,
        BlockedTimeRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Returns all blocked times for the doctor, newest first.</summary>
    Task<IReadOnlyList<BlockedTimeDto>> GetBlockedTimesAsync(
        Guid doctorId,
        Guid requestingUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a blocked time record.
    /// Throws <see cref="Domain.Exceptions.NotFoundException"/> if not found.
    /// Throws <see cref="Domain.Exceptions.UnauthorizedException"/> if the requesting user does not own the profile.
    /// </summary>
    Task DeleteBlockedTimeAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid blockedTimeId,
        CancellationToken cancellationToken = default);

    // ── Schedule management ───────────────────────────────────────────────────

    /// <summary>
    /// Returns the doctor's full weekly schedule (public — no auth required).
    /// </summary>
    Task<ScheduleDto> GetScheduleAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically replaces the doctor's entire weekly schedule.
    /// All existing slots are soft-deleted and the new list is inserted.
    /// Ownership check: <paramref name="requestingUserId"/> must own the profile.
    /// </summary>
    Task<ScheduleDto> SetScheduleAsync(
        Guid doctorId,
        Guid requestingUserId,
        SetScheduleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Adds one availability window. Rejects overlaps (422).</summary>
    Task<DoctorAvailabilityDto> AddSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        ScheduleSlotRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Updates one availability window. Rejects overlaps (422).</summary>
    Task<DoctorAvailabilityDto> UpdateSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid slotId,
        ScheduleSlotRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes one availability window.</summary>
    Task DeleteSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid slotId,
        CancellationToken cancellationToken = default);

    /// <summary>Toggles <c>IsActive</c> on a slot (enable/disable without deleting).</summary>
    Task<DoctorAvailabilityDto> ToggleSlotAsync(
        Guid doctorId,
        Guid requestingUserId,
        Guid slotId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all available (free) time slots for a doctor on a specific date.
    /// Accounts for existing appointments and blocked-time ranges.
    /// Public — no auth required.
    /// </summary>
    Task<IReadOnlyList<TimeSlotDto>> GetAvailableSlotsAsync(
        Guid doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns available slots for each day in [from, to] (capped at 30 days).
    /// Keys are ISO 8601 date strings ("yyyy-MM-dd"). Public — no auth required.
    /// </summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<TimeSlotDto>>> GetAvailableSlotsRangeAsync(
        Guid doctorId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the authenticated doctor's own full profile.
    /// Throws <see cref="Domain.Exceptions.NotFoundException"/> when no doctor
    /// profile is linked to <paramref name="userId"/>.
    /// </summary>
    Task<DoctorDetailDto> GetMyProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes the doctor profile and deactivates their user account (Admin only).</summary>
    Task DeleteDoctorAsync(Guid doctorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the doctor's weekly schedule with a predefined template.
    /// Identical to <see cref="SetScheduleAsync"/> but the slots are computed from the template.
    /// Ownership check: <paramref name="requestingUserId"/> must own the profile.
    /// </summary>
    Task<ScheduleDto> ApplyTemplateAsync(
        Guid doctorId,
        Guid requestingUserId,
        ApplyTemplateRequest request,
        CancellationToken cancellationToken = default);
}
