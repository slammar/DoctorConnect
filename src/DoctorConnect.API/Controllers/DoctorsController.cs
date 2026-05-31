using System.Security.Claims;
using DoctorConnect.API.Swagger;
using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Doctors;
using DoctorConnect.Application.Interfaces;
using AppointmentDTOs = DoctorConnect.Application.DTOs.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

/// <summary>
/// Doctor directory — public browsing, profile management, and doctor-specific operations.
/// </summary>
/// <remarks>
/// Public endpoints (no auth required): Search, GetById.
/// Authenticated endpoints require Role = Doctor and profile ownership.
/// </remarks>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Tags("Doctors")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorService      _service;
    private readonly IAppointmentService _appointments;
    private readonly IAdminService       _admin;

    public DoctorsController(IDoctorService service, IAppointmentService appointments, IAdminService admin)
    {
        _service      = service;
        _appointments = appointments;
        _admin        = admin;
    }

    // ── GET /api/v1/doctors ───────────────────────────────────────────────────

    /// <summary>Search doctors</summary>
    /// <remarks>
    /// Returns a paginated list of verified, available doctors.
    ///
    /// **Filters:**
    /// - `specialtyId` — specialty UUID (takes precedence over `specialty`)
    /// - `specialty` — specialty name in French, Arabic, or code (e.g. `Cardiologie`, `CARDIO`)
    /// - `city` — exact city match (case/accent-insensitive)
    /// - `name` — doctor or clinic name partial match
    /// - `date` — ISO 8601 date; returns only doctors with availability on that weekday
    /// - `minRating` — minimum average rating 0–5
    ///
    /// **Sort (`sortBy`):**
    /// - `Rating` (default) — highest rating first
    /// - `Distance` — nearest first; requires `latitude` + `longitude`
    /// - `Fee` — lowest consultation fee first
    ///
    /// **Distance (`distanceKm`):**
    /// Provide `latitude` and `longitude` to get a `distanceKm` field on each result
    /// and enable `sortBy=Distance`.
    ///
    /// **Pagination:**
    /// - Use `limit` (alias for `pageSize`) to match the `?limit=N` convention.
    /// - `X-Total-Count` and `X-Total-Pages` headers are always returned.
    /// </remarks>
    [HttpGet]
    [AllowAnonymous]
    [OutputCache(Duration = 30)]
    [ReturnsPaginationHeaders]
    [SwaggerOperation(OperationId = "SearchDoctors", Summary = "Search the doctor directory")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<DoctorConnect.Application.DTOs.Doctors.DoctorSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] SearchDoctorsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _service.SearchAsync(query, cancellationToken);

        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();

        return Ok(ApiResponse<PagedResultDto<DoctorConnect.Application.DTOs.Doctors.DoctorSummaryDto>>.Ok(result));
    }

    // ── GET /api/v1/doctors/{id} ──────────────────────────────────────────────

    /// <summary>Get doctor profile</summary>
    /// <remarks>
    /// Returns the full doctor profile including specialty, weekly availability,
    /// today's available time slots (computed fresh), clinic info, and rating.
    ///
    /// **`todayAvailableSlots`** — reflects already-booked and blocked ranges for today
    /// (UTC date). Empty if the doctor has no working hours today.
    /// </remarks>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [OutputCache(Duration = 60)]
    [SwaggerOperation(OperationId = "GetDoctorById", Summary = "Get a doctor's full profile with today's slots")]
    [ProducesResponseType(typeof(ApiResponse<DoctorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<DoctorDetailDto>.Ok(result));
    }

    // ── GET /api/v1/doctors/me ────────────────────────────────────────────────

    /// <summary>Get own doctor profile</summary>
    /// <remarks>
    /// Returns the full profile of the currently authenticated doctor.
    /// Use this to obtain the doctor's profile ID for navigating to the profile page.
    /// </remarks>
    [HttpGet("me")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "GetMyDoctorProfile", Summary = "Get the authenticated doctor's own profile")]
    [ProducesResponseType(typeof(ApiResponse<DoctorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetMyProfileAsync(userId, cancellationToken);
        return Ok(ApiResponse<DoctorDetailDto>.Ok(result));
    }

    // ── PUT /api/v1/doctors/{id} ──────────────────────────────────────────────

    /// <summary>Update doctor profile</summary>
    /// <remarks>
    /// Partial update (PATCH semantics): only non-null fields are applied.
    /// The authenticated user must be the doctor who owns this profile.
    ///
    /// **Updatable fields:** bio, clinicName, clinicAddress, city,
    /// consultationFee, consultationDurationMinutes, isAvailable,
    /// yearsOfExperience, latitude, longitude.
    /// </remarks>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "UpdateDoctorProfile", Summary = "Update own doctor profile")]
    [ProducesResponseType(typeof(ApiResponse<DoctorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateProfile(
        [FromRoute] Guid id,
        [FromBody] UpdateDoctorRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.UpdateProfileAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<DoctorDetailDto>.Ok(result));
    }

    // ── GET /api/v1/doctors/{id}/statistics ──────────────────────────────────

    /// <summary>Get doctor statistics</summary>
    /// <remarks>
    /// Returns aggregate appointment counts, total revenue, and rating data
    /// for the authenticated doctor. Only accessible by the profile owner.
    /// </remarks>
    [HttpGet("{id:guid}/statistics")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "GetDoctorStatistics", Summary = "Get own appointment and revenue statistics")]
    [ProducesResponseType(typeof(ApiResponse<DoctorStatisticsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatistics(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetStatisticsAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<DoctorStatisticsDto>.Ok(result));
    }

    // ── POST /api/v1/doctors/{id}/blocked-times ───────────────────────────────

    /// <summary>Block a time range</summary>
    /// <remarks>
    /// Marks a date/time range as unavailable (vacation, emergency, conference, etc.).
    /// Slots within the range will not be bookable by patients.
    ///
    /// - `startUtc` and `endUtc` must be ISO 8601 UTC timestamps.
    /// - The range can span multiple days (e.g., a week-long vacation).
    /// - Maximum look-ahead: 2 years.
    /// </remarks>
    [HttpPost("{id:guid}/blocked-times")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "AddBlockedTime", Summary = "Block a date/time range for unavailability")]
    [ProducesResponseType(typeof(ApiResponse<BlockedTimeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AddBlockedTime(
        [FromRoute] Guid id,
        [FromBody] BlockedTimeRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.AddBlockedTimeAsync(id, userId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<BlockedTimeDto>.Ok(result));
    }

    // ── GET /api/v1/doctors/{id}/blocked-times ────────────────────────────────

    /// <summary>List blocked times</summary>
    /// <remarks>
    /// Returns all blocked time ranges for the doctor.
    /// Only accessible by the profile owner.
    /// </remarks>
    [HttpGet("{id:guid}/blocked-times")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "GetBlockedTimes", Summary = "List all blocked times for a doctor")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BlockedTimeDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBlockedTimes(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetBlockedTimesAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<BlockedTimeDto>>.Ok(result));
    }

    // ── DELETE /api/v1/doctors/{id}/blocked-times/{blockedTimeId} ─────────────

    /// <summary>Delete blocked time</summary>
    /// <remarks>
    /// Removes a blocked time range. Only accessible by the profile owner.
    /// </remarks>
    [HttpDelete("{id:guid}/blocked-times/{blockedTimeId:guid}")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "DeleteBlockedTime", Summary = "Delete a blocked time range")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteBlockedTime(
        [FromRoute] Guid id,
        [FromRoute] Guid blockedTimeId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _service.DeleteBlockedTimeAsync(id, userId, blockedTimeId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Période bloquée supprimée."));
    }

    // ── GET /api/v1/doctors/{id}/schedule ────────────────────────────────────

    /// <summary>Get doctor schedule</summary>
    /// <remarks>
    /// Returns the doctor's full weekly schedule (recurring availability windows).
    /// Public — no authentication required.
    /// </remarks>
    [HttpGet("{id:guid}/schedule")]
    [AllowAnonymous]
    [OutputCache(Duration = 60)]
    [SwaggerOperation(OperationId = "GetDoctorSchedule", Summary = "Get the doctor's weekly schedule")]
    [ProducesResponseType(typeof(ApiResponse<ScheduleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSchedule(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetScheduleAsync(id, cancellationToken);
        return Ok(ApiResponse<ScheduleDto>.Ok(result));
    }

    // ── PUT /api/v1/doctors/{id}/schedule ─────────────────────────────────────

    /// <summary>Replace doctor schedule</summary>
    /// <remarks>
    /// Atomically replaces the entire weekly schedule. All existing slots are
    /// soft-deleted and the submitted list is inserted. Rejects overlapping slots (422).
    ///
    /// Only accessible by the doctor who owns this profile.
    /// </remarks>
    [HttpPut("{id:guid}/schedule")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "SetDoctorSchedule", Summary = "Replace the doctor's entire weekly schedule")]
    [ProducesResponseType(typeof(ApiResponse<ScheduleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SetSchedule(
        [FromRoute] Guid id,
        [FromBody] SetScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.SetScheduleAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<ScheduleDto>.Ok(result));
    }

    // ── POST /api/v1/doctors/{id}/schedule/slots ──────────────────────────────

    /// <summary>Add availability slot</summary>
    /// <remarks>
    /// Adds a single recurring availability window to the doctor's schedule.
    /// Rejects overlaps with existing active slots on the same day (422).
    ///
    /// Only accessible by the doctor who owns this profile.
    /// </remarks>
    [HttpPost("{id:guid}/schedule/slots")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "AddScheduleSlot", Summary = "Add a single availability slot")]
    [ProducesResponseType(typeof(ApiResponse<DoctorAvailabilityDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AddSlot(
        [FromRoute] Guid id,
        [FromBody] ScheduleSlotRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.AddSlotAsync(id, userId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DoctorAvailabilityDto>.Ok(result));
    }

    // ── PUT /api/v1/doctors/{id}/schedule/slots/{slotId} ──────────────────────

    /// <summary>Update availability slot</summary>
    /// <remarks>
    /// Updates a single availability slot. Rejects overlaps with other active slots
    /// on the same day (self-overlap excluded). Only accessible by the profile owner.
    /// </remarks>
    [HttpPut("{id:guid}/schedule/slots/{slotId:guid}")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "UpdateScheduleSlot", Summary = "Update a single availability slot")]
    [ProducesResponseType(typeof(ApiResponse<DoctorAvailabilityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateSlot(
        [FromRoute] Guid id,
        [FromRoute] Guid slotId,
        [FromBody] ScheduleSlotRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.UpdateSlotAsync(id, userId, slotId, request, cancellationToken);
        return Ok(ApiResponse<DoctorAvailabilityDto>.Ok(result));
    }

    // ── DELETE /api/v1/doctors/{id}/schedule/slots/{slotId} ───────────────────

    /// <summary>Delete availability slot</summary>
    /// <remarks>
    /// Soft-deletes a single availability slot. Only accessible by the profile owner.
    /// </remarks>
    [HttpDelete("{id:guid}/schedule/slots/{slotId:guid}")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "DeleteScheduleSlot", Summary = "Delete a single availability slot")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSlot(
        [FromRoute] Guid id,
        [FromRoute] Guid slotId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _service.DeleteSlotAsync(id, userId, slotId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Créneau supprimé."));
    }

    // ── PATCH /api/v1/doctors/{id}/schedule/slots/{slotId}/toggle ─────────────

    /// <summary>Toggle availability slot</summary>
    /// <remarks>
    /// Flips the `isActive` flag on a slot (enable ↔ disable) without deleting it.
    /// Only accessible by the profile owner.
    /// </remarks>
    [HttpPatch("{id:guid}/schedule/slots/{slotId:guid}/toggle")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "ToggleScheduleSlot", Summary = "Toggle a slot active/inactive")]
    [ProducesResponseType(typeof(ApiResponse<DoctorAvailabilityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleSlot(
        [FromRoute] Guid id,
        [FromRoute] Guid slotId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.ToggleSlotAsync(id, userId, slotId, cancellationToken);
        return Ok(ApiResponse<DoctorAvailabilityDto>.Ok(result));
    }

    // ── GET /api/v1/doctors/{id}/slots ────────────────────────────────────────

    /// <summary>Get available slots for a date</summary>
    /// <remarks>
    /// Returns all generated time slots for the doctor on the specified date,
    /// annotated with `isBooked`, `isBlocked`, and `isPast` flags.
    ///
    /// - `date` — required, ISO 8601 format (`YYYY-MM-DD`)
    /// - Slot duration matches the doctor's `consultationDurationMinutes`
    /// - Past slots (before current UTC time on today's date) are flagged but still returned
    ///
    /// Public — no authentication required.
    /// </remarks>
    [HttpGet("{id:guid}/slots")]
    [AllowAnonymous]
    [OutputCache(Duration = 30)]
    [SwaggerOperation(OperationId = "GetAvailableSlots", Summary = "Get bookable time slots for a doctor on a date")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TimeSlotDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableSlots(
        [FromRoute] Guid id,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (date is null)
            return BadRequest(ApiResponse<object?>.Fail("Le paramètre 'date' est requis (YYYY-MM-DD)."));

        var result = await _service.GetAvailableSlotsAsync(id, date.Value, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TimeSlotDto>>.Ok(result));
    }

    // ── POST /api/v1/doctors (Admin) ──────────────────────────────────────────

    /// <summary>Create a doctor account (Admin only)</summary>
    /// <remarks>
    /// Creates the User account and Doctor profile in one request.
    /// The doctor starts as **unverified** — use `PATCH /api/v1/admin/doctors/{id}/verify` to activate.
    /// </remarks>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(OperationId = "CreateDoctor", Summary = "Admin: create a full doctor account")]
    [ProducesResponseType(typeof(ApiResponse<DoctorDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] AdminCreateDoctorRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var result = await _admin.CreateDoctorAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DoctorDetailDto>.Ok(result, "Doctor account created. Use /admin/doctors/{id}/verify to activate."));
    }

    // ── DELETE /api/v1/doctors/{id} (Admin) ───────────────────────────────────

    /// <summary>Delete a doctor profile (Admin only)</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [SwaggerOperation(OperationId = "DeleteDoctor", Summary = "Admin: soft-delete a doctor profile")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        await _service.DeleteDoctorAsync(id, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Doctor profile deleted."));
    }

    // ── GET /api/v1/doctors/{id}/appointments (Doctor) ────────────────────────

    /// <summary>Get a doctor's appointments (paginated)</summary>
    [HttpGet("{id:guid}/appointments")]
    [Authorize(Roles = "Doctor")]
    [ReturnsPaginationHeaders]
    [SwaggerOperation(OperationId = "GetDoctorAppointments", Summary = "Get doctor appointments by doctor ID")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<AppointmentDTOs.AppointmentSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAppointments(
        [FromRoute] Guid id,
        [FromQuery] AppointmentDTOs.GetAppointmentsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _appointments.GetByDoctorEntityIdAsync(id, query, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<AppointmentDTOs.AppointmentSummaryDto>>.Ok(result));
    }

    // ── GET /api/v1/doctors/{id}/available-slots ──────────────────────────────

    /// <summary>Get available time slots for a date (spec route alias for /slots)</summary>
    [HttpGet("{id:guid}/available-slots")]
    [AllowAnonymous]
    [OutputCache(Duration = 30)]
    [SwaggerOperation(OperationId = "GetAvailableSlotsAlias", Summary = "Get available time slots (alias for /slots)")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TimeSlotDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailableSlotsAlias(
        [FromRoute] Guid id,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (date is null)
            return BadRequest(ApiResponse<object?>.Fail("Le paramètre 'date' est requis (YYYY-MM-DD)."));

        var result = await _service.GetAvailableSlotsAsync(id, date.Value, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TimeSlotDto>>.Ok(result));
    }

    // ── POST /api/v1/doctors/{id}/schedule/template ───────────────────────────

    /// <summary>Apply a schedule template</summary>
    /// <remarks>
    /// Replaces the doctor's entire weekly schedule with a predefined template.
    ///
    /// | Value | Template | Hours |
    /// |-------|----------|-------|
    /// | 0 | StandardWorkweek | Mon–Fri 08:00–17:00 |
    /// | 1 | SplitShift | Mon–Fri 08:00–12:00 and 14:00–18:00 |
    /// | 2 | WeekendClinic | Sat–Sun 09:00–13:00 |
    /// | 3 | MorningOnly | Mon–Sat 08:00–12:00 |
    /// | 4 | EveningOnly | Mon–Fri 17:00–21:00 |
    ///
    /// Only accessible by the doctor who owns this profile.
    /// </remarks>
    [HttpPost("{id:guid}/schedule/template")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "ApplyScheduleTemplate", Summary = "Apply a predefined schedule template")]
    [ProducesResponseType(typeof(ApiResponse<ScheduleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApplyTemplate(
        [FromRoute] Guid id,
        [FromBody] ApplyTemplateRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        
        var userId = GetCurrentUserId();
        var result = await _service.ApplyTemplateAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<ScheduleDto>.Ok(result));
    }

    // ── GET /api/v1/doctors/{id}/slots/range ──────────────────────────────────

    /// <summary>Get available slots for a date range</summary>
    /// <remarks>
    /// Returns a dictionary keyed by date string ("yyyy-MM-dd"), each containing
    /// the list of time slots for that day. Range is capped at 30 days.
    ///
    /// - `from` — start date (inclusive), ISO 8601 (`YYYY-MM-DD`)
    /// - `to` — end date (inclusive), ISO 8601 (`YYYY-MM-DD`)
    ///
    /// Public — no authentication required.
    /// </remarks>
    [HttpGet("{id:guid}/slots/range")]
    [AllowAnonymous]
    [OutputCache(Duration = 30)]
    [SwaggerOperation(OperationId = "GetAvailableSlotsRange", Summary = "Get available slots for a date range (up to 30 days)")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyDictionary<string, IReadOnlyList<TimeSlotDto>>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableSlotsRange(
        [FromRoute] Guid id,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        if (from is null || to is null)
            return BadRequest(ApiResponse<object?>.Fail("Les paramètres 'from' et 'to' sont requis (YYYY-MM-DD)."));

        if (to < from)
            return BadRequest(ApiResponse<object?>.Fail("La date 'to' doit être supérieure ou égale à 'from'."));

        var result = await _service.GetAvailableSlotsRangeAsync(id, from.Value, to.Value, cancellationToken);
        return Ok(ApiResponse<IReadOnlyDictionary<string, IReadOnlyList<TimeSlotDto>>>.Ok(result));
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirstValue("sub");
        return Guid.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Invalid or missing user identity claim.");
    }
}
