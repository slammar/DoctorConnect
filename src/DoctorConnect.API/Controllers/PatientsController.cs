using System.Security.Claims;
using DoctorConnect.Application.DTOs.Appointments;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Patients;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Produces("application/json")]
[Tags("Patients")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService     _service;
    private readonly IAppointmentService _appointments;

    public PatientsController(IPatientService service, IAppointmentService appointments)
    {
        _service      = service;
        _appointments = appointments;
    }

    // ── GET /api/v1/patients/me ────────────────────────────────────────────────

    /// <summary>Get my patient profile</summary>
    [HttpGet("me")]
    [Authorize(Roles = "Patient")]
    [SwaggerOperation(OperationId = "GetMyPatientProfile")]
    [ProducesResponseType(typeof(ApiResponse<PatientProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetMyProfileAsync(userId, cancellationToken);
        return Ok(ApiResponse<PatientProfileDto>.Ok(result));
    }

    // ── GET /api/v1/patients/{id} ─────────────────────────────────────────────

    /// <summary>Get a patient profile by ID</summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [EnableRateLimiting("GlobalPolicy")]
    [SwaggerOperation(OperationId = "GetPatientProfile")]
    [ProducesResponseType(typeof(ApiResponse<PatientProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var result = await _service.GetProfileAsync(id, cancellationToken);

        var userId = GetCurrentUserId();
        var role   = User.FindFirstValue("role");
        if (role is not ("Doctor" or "Admin" or "Staff") && result.Id != id)
            return Forbid();

        return Ok(ApiResponse<PatientProfileDto>.Ok(result));
    }

    // ── PUT /api/v1/patients/{id} ─────────────────────────────────────────────

    /// <summary>Update a patient profile</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Patient")]
    [SwaggerOperation(OperationId = "UpdatePatientProfile")]
    [ProducesResponseType(typeof(ApiResponse<PatientProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdatePatientProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        var result = await _service.UpdateProfileByIdAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<PatientProfileDto>.Ok(result, "Profil mis à jour."));
    }

    // ── PUT /api/v1/patients/me ────────────────────────────────────────────────

    /// <summary>Update my patient profile</summary>
    [HttpPut("me")]
    [Authorize(Roles = "Patient")]
    [SwaggerOperation(OperationId = "UpdateMyPatientProfile")]
    [ProducesResponseType(typeof(ApiResponse<PatientProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdatePatientProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var userId = GetCurrentUserId();
        var result = await _service.UpdateProfileAsync(userId, request, cancellationToken);
        return Ok(ApiResponse<PatientProfileDto>.Ok(result, "Profil mis à jour."));
    }

    // ── GET /api/v1/patients/me/medical-history ────────────────────────────────

    /// <summary>Get my medical history (encrypted at rest)</summary>
    [HttpGet("me/medical-history")]
    [Authorize(Roles = "Patient")]
    [SwaggerOperation(OperationId = "GetMyMedicalHistory")]
    [ProducesResponseType(typeof(ApiResponse<UpdateMedicalHistoryRequest>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyMedicalHistory(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetMedicalHistoryAsync(userId, cancellationToken);
        return Ok(ApiResponse<UpdateMedicalHistoryRequest>.Ok(result));
    }

    // ── PUT /api/v1/patients/me/medical-history ────────────────────────────────

    /// <summary>Save my medical history (encrypted with AES-256)</summary>
    [HttpPut("me/medical-history")]
    [Authorize(Roles = "Patient")]
    [SwaggerOperation(OperationId = "UpdateMyMedicalHistory")]
    [ProducesResponseType(typeof(ApiResponse<UpdateMedicalHistoryRequest>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMyMedicalHistory(
        [FromBody] UpdateMedicalHistoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var userId = GetCurrentUserId();
        var result = await _service.UpdateMedicalHistoryAsync(userId, request, cancellationToken);
        return Ok(ApiResponse<UpdateMedicalHistoryRequest>.Ok(result, "Historique médical mis à jour."));
    }

    // ── GET /api/v1/patients/{id}/appointments ────────────────────────────────

    /// <summary>Get appointments for a patient</summary>
    [HttpGet("{id:guid}/appointments")]
    [Authorize(Roles = "Patient")]
    [SwaggerOperation(OperationId = "GetPatientProfileAppointments")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<AppointmentSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAppointments(
        [FromRoute] Guid id,
        [FromQuery] GetAppointmentsQuery query,
        CancellationToken cancellationToken)
    {
        var userId  = GetCurrentUserId();
        var profile = await _service.GetProfileAsync(id, cancellationToken);
        if (profile.UserId != userId) return Forbid();

        var result = await _appointments.GetPatientAppointmentsAsync(profile.UserId, query, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<AppointmentSummaryDto>>.Ok(result));
    }

    // ── GET /api/v1/patients/{id}/documents ───────────────────────────────────

    /// <summary>Get patient documents</summary>
    [HttpGet("{id:guid}/documents")]
    [Authorize]
    [SwaggerOperation(OperationId = "GetPatientDocuments")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PatientDocumentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocuments([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetDocumentsAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<PatientDocumentDto>>.Ok(result));
    }

    // ── POST /api/v1/patients/{id}/documents ──────────────────────────────────

    /// <summary>Upload a document for a patient</summary>
    /// <remarks>Accepted formats: PDF, JPEG, PNG. Max size: 10 MB.</remarks>
    [HttpPost("{id:guid}/documents")]
    [Authorize(Roles = "Doctor,Patient,Admin")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024 + 4096)]
    [RequestFormLimits(MultipartBodyLengthLimit = 10 * 1024 * 1024 + 4096)]
    [SwaggerOperation(OperationId = "UploadPatientDocument")]
    [ProducesResponseType(typeof(ApiResponse<PatientDocumentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadDocument(
        [FromRoute] Guid id,
        IFormFile file,
        [FromForm] DocumentType documentType = DocumentType.Other,
        [FromForm] string? description = null,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse<object?>.Fail("Aucun fichier fourni."));

        var userId = GetCurrentUserId();
        await using var stream = file.OpenReadStream();
        var upload = new FileUploadRequest
        {
            Content     = stream,
            FileName    = file.FileName,
            ContentType = file.ContentType,
            Length      = file.Length,
        };
        var result = await _service.UploadDocumentAsync(id, userId, upload, documentType, description, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<PatientDocumentDto>.Ok(result, "Document uploadé."));
    }

    // ── DELETE /api/v1/patients/{id}/documents/{docId} ─────────────────────────

    /// <summary>Delete a patient document</summary>
    [HttpDelete("{id:guid}/documents/{docId:guid}")]
    [Authorize(Roles = "Doctor,Patient,Admin")]
    [SwaggerOperation(OperationId = "DeletePatientDocument")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(
        [FromRoute] Guid id,
        [FromRoute] Guid docId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _service.DeleteDocumentAsync(id, docId, userId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Document supprimé."));
    }

    // ── Helper ─────────────────────────────────────────────────────────────────

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(claim, out var userId))
            throw new UnauthorizedException("Identité utilisateur introuvable dans le token.");

        return userId;
    }
}
