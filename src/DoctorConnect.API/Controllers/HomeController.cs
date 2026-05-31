using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

/// <summary>
/// Public home-page data — no authentication required.
/// </summary>
[ApiController]
[Route("api/v1/home")]
[Produces("application/json")]
[Tags("Home")]
public class HomeController : ControllerBase
{
    private readonly IDoctorService _service;

    public HomeController(IDoctorService service) => _service = service;

    // ── GET /api/v1/home/stats ────────────────────────────────────────────────

    /// <summary>Landing page aggregate statistics</summary>
    /// <remarks>
    /// Returns verified doctor count, patient count, active specialty count,
    /// and the number of Tunisian governorates covered (constant: 24).
    /// Results are cached for 10 minutes.
    /// </remarks>
    [HttpGet("stats")]
    [OutputCache(Duration = 600)]
    [SwaggerOperation(OperationId = "GetHomeStats", Summary = "Public landing-page statistics")]
    [ProducesResponseType(typeof(ApiResponse<HomeStatsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var result = await _service.GetHomeStatsAsync(cancellationToken);
        return Ok(ApiResponse<HomeStatsDto>.Ok(result));
    }
}
