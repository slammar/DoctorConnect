using System.Security.Claims;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.DTOs.Reviews;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Tags("Reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _service;

    public ReviewsController(IReviewService service)
    {
        _service = service;
    }

    /// <summary>Submit a review for a completed appointment</summary>
    [HttpPost]
    [Authorize(Roles = "Patient")]
    [EnableRateLimiting("GlobalPolicy")]
    [SwaggerOperation(OperationId = "CreateReview", Summary = "Submit a review for a completed appointment")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateReviewRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        var result = await _service.CreateAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetByDoctor), new { doctorId = result.DoctorId },
            ApiResponse<ReviewDto>.Ok(result, "Review submitted successfully."));
    }

    /// <summary>Get reviews for a doctor</summary>
    [HttpGet("doctor/{doctorId:guid}")]
    [SwaggerOperation(OperationId = "GetDoctorReviews", Summary = "Get paginated reviews for a doctor")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<ReviewDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByDoctor(
        [FromRoute] Guid doctorId,
        [FromQuery] GetDoctorReviewsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetByDoctorIdAsync(doctorId, query, cancellationToken);

        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();

        return Ok(ApiResponse<PagedResultDto<ReviewDto>>.Ok(result));
    }

    /// <summary>Update your own review</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Patient")]
    [SwaggerOperation(OperationId = "UpdateReview", Summary = "Update your own review")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateReviewRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        var result = await _service.UpdateAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<ReviewDto>.Ok(result, "Review updated."));
    }

    /// <summary>Delete a review (patient owner or admin)</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Patient,Admin")]
    [SwaggerOperation(OperationId = "DeleteReview", Summary = "Delete a review")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _service.DeleteAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<string?>.Ok(null, "Review deleted."));
    }

    /// <summary>Get reviews pending moderation for the authenticated doctor's profile</summary>
    [HttpGet("my-pending")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "GetMyPendingReviews", Summary = "Get reviews pending moderation for this doctor")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<ReviewDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyPending(
        [FromQuery] GetPendingReviewsQuery query,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.GetPendingForDoctorAsync(userId, query, cancellationToken);

        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"]  = result.TotalPages.ToString();

        return Ok(ApiResponse<PagedResultDto<ReviewDto>>.Ok(result));
    }

    /// <summary>Doctor accepts or removes a review about their profile</summary>
    [HttpPost("{id:guid}/doctor-moderate")]
    [Authorize(Roles = "Doctor")]
    [SwaggerOperation(OperationId = "DoctorModerateReview", Summary = "Doctor accepts or removes a review")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DoctorModerate(
        [FromRoute] Guid id,
        [FromBody]  DoctorModerateRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        await _service.DoctorModerateAsync(id, userId, request.Approve, cancellationToken);

        var message = request.Approve ? "Avis approuvé et publié." : "Avis supprimé.";
        return Ok(ApiResponse<string?>.Ok(null, message));
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(claim, out var userId))
            throw new UnauthorizedException("Invalid user identity in token.");

        return userId;
    }
}
