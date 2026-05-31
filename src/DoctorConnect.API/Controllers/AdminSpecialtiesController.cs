using System.Security.Claims;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Specialties;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

/// <summary>
/// Admin — specialty catalogue management.
/// All endpoints require Role = Admin.
/// </summary>
[ApiController]
[Route("api/v1/admin/specialties")]
[Produces("application/json")]
[Tags("Admin")]
[Authorize(Roles = "Admin")]
public class AdminSpecialtiesController : ControllerBase
{
    private readonly ISpecialtyService _service;

    public AdminSpecialtiesController(ISpecialtyService service)
    {
        _service = service;
    }

    // ── GET /api/v1/admin/specialties ─────────────────────────────────────────

    /// <summary>List all specialties (admin)</summary>
    /// <remarks>
    /// Returns a paginated list of all specialties including inactive ones.
    /// Set <c>includeInactive=false</c> to mirror the public catalogue.
    /// Each item includes a <c>doctorCount</c> — number of doctors in that specialty.
    /// </remarks>
    [HttpGet]
    [SwaggerOperation(OperationId = "AdminGetSpecialties", Summary = "List all specialties with doctor counts")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<SpecialtyAdminDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool includeInactive = true,
        [FromQuery] int  page            = 1,
        [FromQuery] int  pageSize        = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetAllAsync(includeInactive, page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();

        return Ok(ApiResponse<PagedResultDto<SpecialtyAdminDto>>.Ok(result));
    }

    // ── GET /api/v1/admin/specialties/{id} ────────────────────────────────────

    /// <summary>Get one specialty (admin)</summary>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(OperationId = "AdminGetSpecialtyById", Summary = "Get a specialty by ID")]
    [ProducesResponseType(typeof(ApiResponse<SpecialtyAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<SpecialtyAdminDto>.Ok(result));
    }

    // ── POST /api/v1/admin/specialties ────────────────────────────────────────

    /// <summary>Create specialty</summary>
    /// <remarks>
    /// Creates a new medical specialty.
    /// `code` must be unique, uppercase, and contain only letters, digits, or underscores.
    /// </remarks>
    [HttpPost]
    [SwaggerOperation(OperationId = "AdminCreateSpecialty", Summary = "Create a new specialty")]
    [ProducesResponseType(typeof(ApiResponse<SpecialtyAdminDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateSpecialtyRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = GetCurrentUserId();
        var result  = await _service.CreateAsync(request, adminId, cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<SpecialtyAdminDto>.Ok(result, "Spécialité créée avec succès."));
    }

    // ── PUT /api/v1/admin/specialties/{id} ────────────────────────────────────

    /// <summary>Update specialty</summary>
    /// <remarks>
    /// Partial update — only non-null fields are applied.
    /// `code` is immutable after creation.
    /// </remarks>
    [HttpPut("{id:guid}")]
    [SwaggerOperation(OperationId = "AdminUpdateSpecialty", Summary = "Update a specialty")]
    [ProducesResponseType(typeof(ApiResponse<SpecialtyAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody]  UpdateSpecialtyRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = GetCurrentUserId();
        var result  = await _service.UpdateAsync(id, request, adminId, cancellationToken);
        return Ok(ApiResponse<SpecialtyAdminDto>.Ok(result));
    }

    // ── PATCH /api/v1/admin/specialties/{id}/toggle-active ───────────────────

    /// <summary>Toggle active status</summary>
    /// <remarks>
    /// Flips `isActive` on the specialty.
    /// Deactivated specialties are hidden from the public search filter and doctor registration.
    /// Existing doctors registered under the specialty are not affected.
    /// </remarks>
    [HttpPatch("{id:guid}/toggle-active")]
    [SwaggerOperation(OperationId = "AdminToggleSpecialtyActive", Summary = "Toggle specialty active/inactive")]
    [ProducesResponseType(typeof(ApiResponse<SpecialtyAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleActive(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var adminId = GetCurrentUserId();
        var result  = await _service.ToggleActiveAsync(id, adminId, cancellationToken);

        var msg = result.IsActive
            ? "Spécialité activée."
            : "Spécialité désactivée.";

        return Ok(ApiResponse<SpecialtyAdminDto>.Ok(result, msg));
    }

    // ── DELETE /api/v1/admin/specialties/{id} ─────────────────────────────────

    /// <summary>Delete specialty</summary>
    /// <remarks>
    /// Soft-deletes the specialty.
    /// Fails with **422** if verified doctors are still registered under it —
    /// reassign or deactivate them first.
    /// </remarks>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(OperationId = "AdminDeleteSpecialty", Summary = "Soft-delete a specialty")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Spécialité supprimée."));
    }

    // ── Private helper ────────────────────────────────────────────────────────

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirstValue("sub");
        return Guid.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Invalid or missing user identity claim.");
    }
}
