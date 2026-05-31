using System.Security.Claims;
using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoctorConnect.API.Controllers;

[ApiController]
[Route("api/v1/admin/users")]
[Produces("application/json")]
[Tags("Admin - Users")]
[Authorize(Roles = "Admin")]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUsersService _users;

    public AdminUsersController(IAdminUsersService users)
    {
        _users = users;
    }

    private Guid AdminId => Guid.Parse(User.FindFirstValue("sub")!);

    /// <summary>Search and list all users with optional filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<AdminUserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] UserSearchQuery query, CancellationToken cancellationToken)
    {
        var result = await _users.SearchAsync(query, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        Response.Headers["X-Total-Pages"] = result.TotalPages.ToString();
        return Ok(ApiResponse<PagedResultDto<AdminUserDto>>.Ok(result));
    }

    /// <summary>Get a single user by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _users.GetByIdAsync(id, cancellationToken);
            return Ok(ApiResponse<AdminUserDto>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>Activate a user account.</summary>
    [HttpPatch("{id:guid}/activate")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _users.ActivateAsync(id, AdminId, cancellationToken);
            return Ok(ApiResponse<AdminUserDto>.Ok(result, "Compte activé."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>Deactivate a user account with a reason.</summary>
    [HttpPatch("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(
        [FromRoute] Guid id,
        [FromBody] DeactivateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try
        {
            var result = await _users.DeactivateAsync(id, AdminId, request.Reason, cancellationToken);
            return Ok(ApiResponse<AdminUserDto>.Ok(result, "Compte désactivé."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>Soft-delete a user account with PII anonymization.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _users.DeleteAsync(id, AdminId, cancellationToken);
            return Ok(ApiResponse<object?>.Ok(null, "Compte supprimé."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>Reset a user's password to a server-generated temporary password.</summary>
    [HttpPost("{id:guid}/reset-password")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var tempPassword = await _users.ResetPasswordAsync(id, AdminId, cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { temporaryPassword = tempPassword },
                "Mot de passe réinitialisé. Communiquez le mot de passe temporaire à l'utilisateur."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
    }
}
