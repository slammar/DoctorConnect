using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Doctors;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

/// <summary>
/// Medical specialty reference data.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Tags("Doctors")]
public class SpecialtiesController : ControllerBase
{
    private readonly IDoctorService _service;

    public SpecialtiesController(IDoctorService service)
    {
        _service = service;
    }

    // ── GET /api/v1/specialties ───────────────────────────────────────────────

    /// <summary>List all specialties</summary>
    /// <remarks>
    /// Returns the full catalog of active medical specialties, ordered by display order.
    /// Used to populate specialty filter dropdowns in the UI.
    /// Results are cached for 30 minutes.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpGet]
    [OutputCache(Duration = 1800)]
    [SwaggerOperation(
        OperationId = "GetSpecialties",
        Summary     = "List all active medical specialties")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SpecialtyDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _service.GetSpecialtiesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SpecialtyDto>>.Ok(result));
    }
}
