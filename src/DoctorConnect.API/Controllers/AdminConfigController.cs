using System.Security.Claims;
using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/admin/config")]
[Produces("application/json")]
[Tags("Admin - Config")]
[Authorize(Roles = "Admin")]
public class AdminConfigController : ControllerBase
{
    private readonly ISystemSettingsService _settings;

    public AdminConfigController(ISystemSettingsService settings)
    {
        _settings = settings;
    }

    private Guid AdminId => Guid.Parse(User.FindFirstValue("sub")!);

    /// <summary>Returns all system settings grouped by category.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyDictionary<string, IReadOnlyList<SystemSettingDto>>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _settings.GetAllGroupedAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyDictionary<string, IReadOnlyList<SystemSettingDto>>>.Ok(result));
    }

    /// <summary>Returns the raw value for a single setting key.</summary>
    [HttpGet("{key}")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] string key, CancellationToken cancellationToken)
    {
        var value = await _settings.GetRawAsync(key, cancellationToken);
        if (value is null) return NotFound(ApiResponse<object>.Fail($"Setting '{key}' not found."));
        return Ok(ApiResponse<string>.Ok(value));
    }

    /// <summary>Bulk-update multiple settings in a single request.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkUpdate(
        [FromBody] List<BulkSettingUpdate> updates,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var pairs = updates.Select(u => (u.Key, u.Value));
        await _settings.BulkSetAsync(pairs, AdminId, cancellationToken);

        return Ok(ApiResponse<object?>.Ok(null, $"{updates.Count} paramètre(s) mis à jour."));
    }
}
