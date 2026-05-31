using System.Security.Claims;
using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Patients;
using DoctorConnect.Application.DTOs.Reviews;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Tags("Admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService   _admin;
    private readonly IPatientService _patients;
    private readonly IReviewService  _reviews;

    public AdminController(IAdminService admin, IPatientService patients, IReviewService reviews)
    {
        _admin    = admin;
        _patients = patients;
        _reviews  = reviews;
    }

    // ── GET /api/v1/admin/doctors/pending ─────────────────────────────────────

    /// <summary>Returns a paginated list of doctors awaiting verification.</summary>
    [HttpGet("doctors/pending")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<PendingDoctorDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingDoctors(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _admin.GetPendingDoctorsAsync(page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResultDto<PendingDoctorDto>>.Ok(result));
    }

    // ── PATCH /api/v1/admin/doctors/{id}/verify ───────────────────────────────

    /// <summary>Approve or reject a doctor account.</summary>
    [HttpPatch("doctors/{id:guid}/verify")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyDoctor(
        [FromRoute] Guid id, [FromBody] VerifyDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = Guid.Parse(User.FindFirstValue("sub")!);
        await _admin.VerifyDoctorAsync(id, request, adminId, cancellationToken);

        var msg = request.Approve
            ? "Compte médecin vérifié et activé."
            : "Compte médecin rejeté et désactivé.";

        return Ok(ApiResponse<object?>.Ok(null, msg));
    }

    // ── GET /api/v1/admin/patients ────────────────────────────────────────────

    /// <summary>Search patients — admin only.</summary>
    [HttpGet("patients")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<PatientSearchResultDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchPatients(
        [FromQuery] string? search = null,
        [FromQuery] int page       = 1,
        [FromQuery] int pageSize   = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _patients.SearchAsync(search, page, pageSize, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<PatientSearchResultDto>>.Ok(result));
    }

    // ── GET /api/v1/admin/reviews/pending ─────────────────────────────────────

    /// <summary>Returns reviews pending moderation.</summary>
    [HttpGet("reviews/pending")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<ReviewDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingReviews(
        [FromQuery] GetPendingReviewsQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await _reviews.GetPendingAsync(query, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<ReviewDto>>.Ok(result));
    }

    // ── PATCH /api/v1/admin/reviews/{id}/moderate ─────────────────────────────

    /// <summary>Approve or reject a review.</summary>
    [HttpPatch("reviews/{id:guid}/moderate")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ModerateReview(
        [FromRoute] Guid id,
        [FromBody]  ModerateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var adminId = Guid.Parse(User.FindFirstValue("sub")!);
        var result  = await _reviews.ModerateAsync(id, adminId, request, cancellationToken);

        var msg = request.Approve ? "Avis approuvé." : "Avis rejeté et supprimé.";
        return Ok(ApiResponse<ReviewDto>.Ok(result, msg));
    }
}
