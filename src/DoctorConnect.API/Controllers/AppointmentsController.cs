using System.Security.Claims;
using DoctorConnect.API.Swagger;
using DoctorConnect.Application.DTOs.Appointments;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

/// <summary>
/// Manages medical appointments between patients and doctors.
/// </summary>
/// <remarks>
/// ## Workflow
/// ```
/// Patient books (POST /)  →  Doctor confirms (PATCH /{id}/confirm)
///   →  Appointment occurs  →  Doctor completes (PATCH /{id}/complete)
/// ```
/// Either party can cancel (PATCH /{id}/cancel) up to 2 hours before the scheduled time.
/// </remarks>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Produces("application/json")]
[Tags("Appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _service;
    private readonly ILogger<AppointmentsController> _logger;

    public AppointmentsController(IAppointmentService service, ILogger<AppointmentsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // ── POST /api/v1/appointments ─────────────────────────────────────────────

    /// <summary>Book a new appointment</summary>
    /// <remarks>
    /// Books a consultation slot with a doctor.
    ///
    /// **Business rules enforced:**
    /// - Appointment must be ≥ 30 minutes in the future
    /// - Time slot must fall within the doctor's declared availability
    /// - No overlapping appointments for the same doctor (concurrent-safe via rowversion)
    ///
    /// **Sample request:**
    /// ```json
    /// {
    ///   "doctorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    ///   "scheduledAt": "2026-04-20T09:00:00Z",
    ///   "reason": "Consultation de suivi — douleurs thoraciques légères",
    ///   "isFirstVisit": false,
    ///   "isVirtual": false
    /// }
    /// ```
    /// </remarks>
    /// <param name="request">Appointment details</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The created appointment with full details</returns>
    [HttpPost]
    [AllowAnonymous]   // Optional auth — patient is resolved inside service if authenticated
    [EnableRateLimiting("GlobalPolicy")]
    [SwaggerOperation(
        OperationId = "CreateAppointment",
        Summary     = "Book a new appointment",
        Description = "Creates a pending appointment for the authenticated patient.")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        // Optional auth: authenticated users use their own ID; anonymous gets Guid.Empty
        // (service will validate that the patient exists or create a guest record)
        var userId = TryGetCurrentUserId() ?? Guid.Empty;
        if (userId == Guid.Empty)
            return Unauthorized(ApiResponse<object?>.Fail("Authentication required to book an appointment."));

        var result = await _service.CreateAsync(userId, request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment booked successfully."));
    }

    // ── GET /api/v1/appointments/{id} ─────────────────────────────────────────

    /// <summary>Get appointment details</summary>
    /// <remarks>
    /// Returns full appointment details including patient and doctor info.
    /// Access is restricted to the **patient** or **doctor** of this specific appointment.
    /// </remarks>
    /// <param name="id">The appointment's unique identifier</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(
        OperationId = "GetAppointmentById",
        Summary     = "Get appointment details")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetByIdAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result));
    }

    // ── GET /api/v1/appointments/my ───────────────────────────────────────────

    /// <summary>Get my appointments (paginated)</summary>
    /// <remarks>
    /// Returns the authenticated patient's appointment history, most recent first.
    ///
    /// **Pagination headers returned:**
    /// - `X-Total-Count` — total number of matching appointments
    /// - `X-Total-Pages` — total pages for the given `pageSize`
    ///
    /// **Usage in Angular:**
    /// ```typescript
    /// this.http.get&lt;AppointmentSummaryDto[]&gt;('/api/v1/appointments/my', {
    ///   observe: 'response',
    ///   params: { page: 1, pageSize: 10, status: 'Confirmed' }
    /// }).subscribe(response => {
    ///   const total = response.headers.get('X-Total-Count');
    /// });
    /// ```
    /// </remarks>
    /// <param name="query">Pagination and filter parameters</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpGet("my")]
    [Authorize]   // Patient AND Doctor — role-specific dispatch happens below
    [ReturnsPaginationHeaders]
    [SwaggerOperation(
        OperationId = "GetMyAppointments",
        Summary     = "Get my appointments (paginated)")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<AppointmentSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAppointments(
        [FromQuery] GetAppointmentsQuery query,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var role   = User.FindFirstValue("role");

        if (role is "Admin" or "Staff")
        {
            Response.Headers["X-Total-Count"] = "0";
            Response.Headers["X-Total-Pages"]  = "0";
            return Ok(ApiResponse<PagedResultDto<AppointmentSummaryDto>>.Ok(
                PagedResultDto<AppointmentSummaryDto>.Create([], 0, 1, query.PageSize > 0 ? query.PageSize : 20)));
        }

        var result = role == "Doctor"
            ? await _service.GetDoctorAppointmentsAsync(userId, query, cancellationToken)
            : await _service.GetPatientAppointmentsAsync(userId, query, cancellationToken);

        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();

        return Ok(ApiResponse<PagedResultDto<AppointmentSummaryDto>>.Ok(result));
    }

    // ── GET /api/v1/appointments/doctor/{doctorId}/schedule ───────────────────

    /// <summary>Get a doctor's daily schedule</summary>
    /// <remarks>
    /// Returns all non-cancelled appointments for the given doctor on the specified date.
    /// Results are ordered by start time.
    /// Requires **Doctor**, **Admin**, or **Staff** role.
    /// </remarks>
    /// <param name="doctorId">The doctor's unique identifier</param>
    /// <param name="date">Calendar date (defaults to today UTC if omitted)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpGet("doctor/{doctorId:guid}/schedule")]
    [Authorize(Roles = "Doctor,Admin,Staff")]
    [SwaggerOperation(
        OperationId = "GetDoctorSchedule",
        Summary     = "Get a doctor's daily schedule")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AppointmentDetailDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDoctorSchedule(
        [FromRoute] Guid doctorId,
        [FromQuery, SwaggerParameter(Description = "Date in ISO 8601 format. Defaults to today UTC.")] DateTime? date,
        CancellationToken cancellationToken)
    {
        var targetDate = date?.Date ?? DateTime.UtcNow.Date;
        var result = await _service.GetDoctorDailyScheduleAsync(doctorId, targetDate, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AppointmentDetailDto>>.Ok(result));
    }

    // ── PUT /api/v1/appointments/{id} ─────────────────────────────────────────

    /// <summary>Update a pending or confirmed appointment</summary>
    /// <remarks>
    /// Allows the patient or doctor to reschedule or update details.
    ///
    /// - Rescheduling (changing `scheduledAt`) sets status to **Rescheduled** and re-validates availability.
    /// - Completed and cancelled appointments cannot be updated.
    /// - Returns `409 Conflict` if the new time slot is already taken.
    /// </remarks>
    /// <param name="id">Appointment ID</param>
    /// <param name="request">Fields to update (all optional — send only what changes)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpPut("{id:guid}")]
    [SwaggerOperation(
        OperationId = "UpdateAppointment",
        Summary     = "Update a pending or confirmed appointment")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        var result = await _service.UpdateAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment updated."));
    }

    // ── PATCH /api/v1/appointments/{id}/confirm ───────────────────────────────

    /// <summary>Confirm a pending appointment</summary>
    /// <remarks>
    /// Only the **assigned doctor** can confirm.
    /// Transitions status from `Pending` → `Confirmed`.
    /// The patient will receive a confirmation notification.
    /// </remarks>
    /// <param name="id">Appointment ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpPatch("{id:guid}/confirm")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(
        OperationId = "ConfirmAppointment",
        Summary     = "Confirm a pending appointment")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Confirm(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.ConfirmAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment confirmed."));
    }

    // ── PATCH /api/v1/appointments/{id}/cancel ────────────────────────────────

    /// <summary>Cancel an appointment</summary>
    /// <remarks>
    /// Either the **patient** or the **assigned doctor** can cancel.
    ///
    /// **Cancellation rules:**
    /// - Cannot cancel less than **2 hours** before the scheduled time.
    /// - Cannot cancel a completed appointment.
    /// - Reason is mandatory (min 10 characters).
    ///
    /// **Sample request:**
    /// ```json
    /// { "reason": "Indisponibilité imprévue — urgence familiale" }
    /// ```
    /// </remarks>
    /// <param name="id">Appointment ID</param>
    /// <param name="request">Cancellation reason</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpPatch("{id:guid}/cancel")]
    [SwaggerOperation(
        OperationId = "CancelAppointment",
        Summary     = "Cancel an appointment")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cancel(
        [FromRoute] Guid id,
        [FromBody] CancelAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        var result = await _service.CancelAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment cancelled."));
    }

    // ── PATCH /api/v1/appointments/{id}/complete ──────────────────────────────

    /// <summary>Mark an appointment as completed</summary>
    /// <remarks>
    /// Only the **assigned doctor** can mark as completed.
    /// Appointment must be in `Confirmed` status.
    /// The doctor can optionally add post-consultation notes.
    /// </remarks>
    /// <param name="id">Appointment ID</param>
    /// <param name="notes">Optional post-consultation notes (visible only to doctor)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpPatch("{id:guid}/complete")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(
        OperationId = "CompleteAppointment",
        Summary     = "Mark an appointment as completed")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Complete(
        [FromRoute] Guid id,
        [FromBody, SwaggerParameter(Description = "Optional post-consultation notes.")] string? notes,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.CompleteAsync(id, userId, notes, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment completed."));
    }

    // ── DELETE /api/v1/appointments/{id} (spec: cancel = DELETE) ─────────────

    /// <summary>Cancel an appointment</summary>
    /// <remarks>Spec-compliant DELETE route. Requires a cancellation reason in the request body.</remarks>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [SwaggerOperation(OperationId = "CancelAppointmentDelete", Summary = "Cancel appointment (DELETE verb, spec-compliant)")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelDelete(
        [FromRoute] Guid id,
        [FromBody] CancelAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var userId = GetCurrentUserId();
        var result = await _service.CancelAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment cancelled."));
    }

    // ── POST /api/v1/appointments/{id}/confirm (spec verb = POST) ─────────────

    /// <summary>Confirm a pending appointment (POST verb, spec-compliant)</summary>
    [HttpPost("{id:guid}/confirm")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "ConfirmAppointmentPost", Summary = "Confirm appointment (POST verb, spec-compliant)")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ConfirmPost(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.ConfirmAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment confirmed."));
    }

    // ── POST /api/v1/appointments/{id}/complete (spec verb = POST) ────────────

    /// <summary>Mark an appointment as completed (POST verb, spec-compliant)</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "CompleteAppointmentPost", Summary = "Complete appointment (POST verb, spec-compliant)")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CompletePost(
        [FromRoute] Guid id,
        [FromBody] string? notes,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.CompleteAsync(id, userId, notes, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment completed."));
    }

    // ── POST /api/v1/appointments/{id}/reschedule ──────────────────────────────

    /// <summary>Reschedule an appointment to a new date/time</summary>
    [HttpPost("{id:guid}/reschedule")]
    [Authorize]
    [SwaggerOperation(OperationId = "RescheduleAppointment", Summary = "Reschedule an appointment")]
    [ProducesResponseType(typeof(ApiResponse<AppointmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Reschedule(
        [FromRoute] Guid id,
        [FromBody] RescheduleAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var userId = GetCurrentUserId();
        var result = await _service.RescheduleAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<AppointmentDetailDto>.Ok(result, "Appointment rescheduled."));
    }

    // ── GET /api/v1/appointments/patient/{patientId} ──────────────────────────

    /// <summary>Get all appointments for a patient (by patient UserId)</summary>
    [HttpGet("patient/{patientId:guid}")]
    [Authorize(Roles = "Patient,Admin")]
    [ReturnsPaginationHeaders]
    [SwaggerOperation(OperationId = "GetPatientAppointments", Summary = "Get appointments for a patient")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<AppointmentSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPatientAppointments(
        [FromRoute] Guid patientId,
        [FromQuery] GetAppointmentsQuery query,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var role   = User.FindFirstValue("role");

        if (role != "Admin" && userId != patientId)
            return Forbid();

        var result = await _service.GetPatientAppointmentsAsync(patientId, query, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<AppointmentSummaryDto>>.Ok(result));
    }

    // ── GET /api/v1/appointments/doctor/{doctorId} ────────────────────────────

    /// <summary>Get all appointments for a doctor (by Doctor entity ID)</summary>
    [HttpGet("doctor/{doctorId:guid}")]
    [Authorize(Roles = "Doctor,Admin")]
    [ReturnsPaginationHeaders]
    [SwaggerOperation(OperationId = "GetDoctorAppointmentsById", Summary = "Get appointments for a doctor by doctor ID")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<AppointmentSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDoctorAppointments(
        [FromRoute] Guid doctorId,
        [FromQuery] GetAppointmentsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetByDoctorEntityIdAsync(doctorId, query, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<AppointmentSummaryDto>>.Ok(result));
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(claim, out var userId))
            throw new Domain.Exceptions.UnauthorizedException("Invalid user identity in token.");

        return userId;
    }

    private Guid? TryGetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
