using System.Security.Claims;
using DoctorConnect.API.Swagger;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace DoctorConnect.API.Controllers;

/// <summary>
/// File upload operations — currently limited to user avatar images.
/// </summary>
/// <remarks>
/// All endpoints require authentication.
/// Each user can only manage their own avatar.
///
/// **Supported formats:** JPEG, PNG, WebP (validated via magic bytes — not just Content-Type).
/// **Maximum size:** 5 MB.
///
/// Uploaded files are served as static content under <c>/uploads/</c>.
/// </remarks>
[ApiController]
[Route("api/v1/uploads")]
[Produces("application/json")]
[Authorize]
[Tags("Uploads")]
public class UploadsController : ControllerBase
{
    private readonly IUploadService _uploadService;

    // Accepted MIME types — checked before forwarding to the service layer
    private static readonly string[] AllowedMimeTypes =
        ["image/jpeg", "image/png", "image/webp"];

    public UploadsController(IUploadService uploadService)
    {
        _uploadService = uploadService;
    }

    // ── POST /api/v1/uploads/avatar ───────────────────────────────────────────

    /// <summary>Upload profile picture</summary>
    /// <remarks>
    /// Replaces the authenticated user's avatar with the uploaded image.
    ///
    /// **Rules:**
    /// - Accepted formats: JPEG, PNG, WebP (validated via magic bytes).
    /// - Maximum size: 5 MB.
    /// - The previous avatar is deleted from storage automatically.
    ///
    /// The returned `url` can be stored and used in `&lt;img src="..."&gt;` directly.
    /// </remarks>
    [HttpPost("avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024 + 4096)] // 5 MB + small multipart overhead
    [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024 + 4096)]
    [SwaggerOperation(OperationId = "UploadAvatar", Summary = "Upload or replace own profile picture")]
    [ProducesResponseType(typeof(ApiResponse<UploadResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UploadAvatar(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        // Fast-reject before magic-byte check: verify declared Content-Type
        if (!AllowedMimeTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(ApiResponse<object?>.Fail(
                "Seuls les formats JPEG, PNG et WebP sont acceptés."));
        }

        var userId = GetCurrentUserId();

        await using var stream = file.OpenReadStream();

        var request = new FileUploadRequest
        {
            Content     = stream,
            FileName    = file.FileName,
            ContentType = file.ContentType,
            Length      = file.Length,
        };

        var result = await _uploadService.UploadAvatarAsync(userId, request, cancellationToken);
        return Ok(ApiResponse<UploadResultDto>.Ok(result, "Avatar mis à jour avec succès."));
    }

    // ── DELETE /api/v1/uploads/avatar ─────────────────────────────────────────

    /// <summary>Delete profile picture</summary>
    /// <remarks>
    /// Removes the authenticated user's avatar from storage and clears the database reference.
    /// Idempotent — returns 200 even when the user has no avatar.
    /// </remarks>
    [HttpDelete("avatar")]
    [SwaggerOperation(OperationId = "DeleteAvatar", Summary = "Remove own profile picture")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        await _uploadService.DeleteAvatarAsync(userId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Avatar supprimé."));
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(claim, out var userId))
            throw new UnauthorizedException("Identité utilisateur introuvable dans le token.");

        return userId;
    }
}
