using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;

namespace DoctorConnect.Application.Interfaces;

public interface IAdminUsersService
{
    Task<PagedResultDto<AdminUserDto>> SearchAsync(UserSearchQuery query, CancellationToken cancellationToken = default);
    Task<AdminUserDto> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<AdminUserDto> ActivateAsync(Guid userId, Guid adminId, CancellationToken cancellationToken = default);
    Task<AdminUserDto> DeactivateAsync(Guid userId, Guid adminId, string reason, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid userId, Guid adminId, CancellationToken cancellationToken = default);
    Task<string> ResetPasswordAsync(Guid userId, Guid adminId, CancellationToken cancellationToken = default);
}
