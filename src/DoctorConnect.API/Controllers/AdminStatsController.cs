using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/admin/stats")]
[Produces("application/json")]
[Tags("Admin - Stats")]
[Authorize(Roles = "Admin")]
public class AdminStatsController : ControllerBase
{
    private readonly IAdminStatsService _stats;

    public AdminStatsController(IAdminStatsService stats)
    {
        _stats = stats;
    }

    /// <summary>Returns full admin dashboard statistics (cached 10 min).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<AdminDashboardStatsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await _stats.GetDashboardStatsAsync(cancellationToken);
        return Ok(ApiResponse<AdminDashboardStatsDto>.Ok(result));
    }

    /// <summary>Returns appointment counts over time.</summary>
    [HttpGet("appointments")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DataPoint>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAppointmentsOverTime(
        [FromQuery] DateTime? from     = null,
        [FromQuery] DateTime? to       = null,
        [FromQuery] string    groupBy  = "day",
        CancellationToken cancellationToken = default)
    {
        var start = DateTime.SpecifyKind(from ?? DateTime.UtcNow.AddDays(-30), DateTimeKind.Utc);
        var end   = DateTime.SpecifyKind(to   ?? DateTime.UtcNow,              DateTimeKind.Utc);
        var result = await _stats.GetAppointmentsOverTimeAsync(start, end, groupBy, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<DataPoint>>.Ok(result));
    }

    /// <summary>Returns revenue totals over time.</summary>
    [HttpGet("revenue")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DataPoint>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRevenueOverTime(
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to   = null,
        CancellationToken cancellationToken = default)
    {
        var start = DateTime.SpecifyKind(from ?? DateTime.UtcNow.AddDays(-30), DateTimeKind.Utc);
        var end   = DateTime.SpecifyKind(to   ?? DateTime.UtcNow,              DateTimeKind.Utc);
        var result = await _stats.GetRevenueOverTimeAsync(start, end, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<DataPoint>>.Ok(result));
    }

    /// <summary>Returns appointment and fee stats grouped by specialty.</summary>
    [HttpGet("specialties")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SpecialtyStatDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpecialtyStats(CancellationToken cancellationToken)
    {
        var result = await _stats.GetSpecialtyStatsAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SpecialtyStatDto>>.Ok(result));
    }
}
