using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/admin/audit-logs")]
[Produces("application/json")]
[Tags("Admin - Audit")]
[Authorize(Roles = "Admin")]
public class AdminAuditController : ControllerBase
{
    private readonly IAuditLogQueryService _auditQuery;

    public AdminAuditController(IAuditLogQueryService auditQuery)
    {
        _auditQuery = auditQuery;
    }

    /// <summary>Search audit logs with optional filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] AuditLogQuery query, CancellationToken cancellationToken)
    {
        var result = await _auditQuery.SearchAsync(query, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"] = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<AuditLogDto>>.Ok(result));
    }

    /// <summary>Get a single audit log entry by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AuditLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var result = await _auditQuery.GetByIdAsync(id, cancellationToken);
        if (result is null) return NotFound(ApiResponse<object>.Fail("Audit log not found."));
        return Ok(ApiResponse<AuditLogDto>.Ok(result));
    }

    /// <summary>Get full change history for a specific entity.</summary>
    [HttpGet("entity/{entityType}/{entityId}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEntityHistory(
        [FromRoute] string entityType,
        [FromRoute] string entityId,
        CancellationToken cancellationToken)
    {
        var result = await _auditQuery.GetEntityHistoryAsync(entityType, entityId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AuditLogDto>>.Ok(result));
    }
}
