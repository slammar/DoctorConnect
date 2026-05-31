using System.Security.Cryptography;
using DoctorConnect.Application.DTOs.Admin;
using DoctorConnect.Application.DTOs.Common;
using DoctorConnect.Application.Interfaces;
using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Enums;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Admin;

public sealed class AdminUsersService : IAdminUsersService
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditService        _audit;
    private readonly IPasswordHasher      _hasher;

    public AdminUsersService(ApplicationDbContext context, IAuditService audit, IPasswordHasher hasher)
    {
        _context = context;
        _audit   = audit;
        _hasher  = hasher;
    }

    public async Task<PagedResultDto<AdminUserDto>> SearchAsync(
        UserSearchQuery query, CancellationToken cancellationToken = default)
    {
        var q = _context.Users.IgnoreQueryFilters().Where(u => !u.IsDeleted).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.ToLower();
            q = q.Where(u =>
                (u.FirstName + " " + u.LastName).ToLower().Contains(s) ||
                (u.Email != null && u.Email.ToLower().Contains(s)) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(query.Role) && Enum.TryParse<UserRole>(query.Role, true, out var role))
            q = q.Where(u => u.Role == role);

        if (query.IsActive.HasValue)
            q = q.Where(u => u.IsActive == query.IsActive.Value);

        var total = await q.CountAsync(cancellationToken);

        var users = await q
            .OrderByDescending(u => u.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.Role, u.IsActive, u.IsEmailVerified, u.CreatedAt, u.UpdatedAt })
            .ToListAsync(cancellationToken);

        var userIds    = users.Select(u => u.Id).ToList();
        var apptCounts = await _context.Appointments
            .IgnoreQueryFilters()
            .Where(a => userIds.Contains(a.PatientId) && !a.IsDeleted)
            .GroupBy(a => a.PatientId)
            .Select(g => new { PatientId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.PatientId, x => x.Count, cancellationToken);

        var dtos = users.Select(u => new AdminUserDto
        {
            Id               = u.Id,
            FullName         = $"{u.FirstName} {u.LastName}",
            Email            = u.Email,
            PhoneNumber      = u.PhoneNumber,
            Role             = u.Role.ToString(),
            IsActive         = u.IsActive,
            IsEmailVerified  = u.IsEmailVerified,
            CreatedAt        = u.CreatedAt,
            UpdatedAt        = u.UpdatedAt,
            AppointmentCount = apptCounts.GetValueOrDefault(u.Id, 0),
        }).ToList();

        return new PagedResultDto<AdminUserDto>
        {
            Items      = dtos,
            TotalCount = total,
            Page       = query.Page,
            PageSize   = query.PageSize,
        };
    }

    public async Task<AdminUserDto> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var u = await _context.Users
            .IgnoreQueryFilters()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var apptCount = await _context.Appointments
            .IgnoreQueryFilters()
            .CountAsync(a => a.PatientId == userId && !a.IsDeleted, cancellationToken);

        return MapToDto(u, apptCount);
    }

    public async Task<AdminUserDto> ActivateAsync(Guid userId, Guid adminId, CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedAsync(userId, cancellationToken);
        var old  = user.IsActive;
        user.IsActive = true;
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("UserActivated", "User", userId.ToString(),
            oldValue: new { isActive = old }, newValue: new { isActive = true },
            cancellationToken: cancellationToken);
        return await GetByIdAsync(userId, cancellationToken);
    }

    public async Task<AdminUserDto> DeactivateAsync(
        Guid userId, Guid adminId, string reason, CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedAsync(userId, cancellationToken);
        var old  = user.IsActive;
        user.IsActive    = false;
        user.RefreshToken = null;
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("UserDeactivated", "User", userId.ToString(),
            oldValue: new { isActive = old }, newValue: new { isActive = false, reason },
            cancellationToken: cancellationToken);
        return await GetByIdAsync(userId, cancellationToken);
    }

    public async Task DeleteAsync(Guid userId, Guid adminId, CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedAsync(userId, cancellationToken);
        var anonId = Guid.NewGuid().ToString("N")[..8];
        user.Email        = $"deleted_{anonId}@removed.invalid";
        user.PhoneNumber  = null;
        user.FirstName    = "Deleted";
        user.LastName     = "User";
        user.IsDeleted    = true;
        user.IsActive     = false;
        user.RefreshToken = null;
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("UserDeleted", "User", userId.ToString(),
            cancellationToken: cancellationToken);
    }

    public async Task<string> ResetPasswordAsync(Guid userId, Guid adminId, CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedAsync(userId, cancellationToken);

        // Generate a secure temporary password: 3 groups separated by hyphens
        var tempPassword = $"{RandomSegment(4)}-{RandomSegment(4)}-{RandomSegment(4)}";

        user.PasswordHash = _hasher.Hash(tempPassword);
        user.RefreshToken = null; // force re-login
        await _context.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync("PasswordReset", "User", userId.ToString(),
            newValue: new { resetBy = adminId },
            cancellationToken: cancellationToken);

        return tempPassword;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string RandomSegment(int length)
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no ambiguous I/O/0/1
        return new string(Enumerable.Range(0, length)
            .Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)])
            .ToArray());
    }

    private static AdminUserDto MapToDto(User u, int apptCount = 0) => new()
    {
        Id               = u.Id,
        FullName         = $"{u.FirstName} {u.LastName}",
        Email            = u.Email,
        PhoneNumber      = u.PhoneNumber,
        Role             = u.Role.ToString(),
        IsActive         = u.IsActive,
        IsEmailVerified  = u.IsEmailVerified,
        CreatedAt        = u.CreatedAt,
        UpdatedAt        = u.UpdatedAt,
        AppointmentCount = apptCount,
    };

    private async Task<User> GetTrackedAsync(Guid userId, CancellationToken ct)
        => await _context.Users
            .IgnoreQueryFilters()
            .AsTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");
}
