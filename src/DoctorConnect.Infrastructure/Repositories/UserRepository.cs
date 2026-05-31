using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DoctorConnect.Infrastructure.Repositories;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context) { }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => await _dbSet.FirstOrDefaultAsync(
            u => u.Email != null && u.Email.ToLower() == email.ToLower(),
            cancellationToken);

    public async Task<bool> IsEmailTakenAsync(string email, CancellationToken cancellationToken = default)
        => await _dbSet.AnyAsync(
            u => u.Email != null && u.Email.ToLower() == email.ToLower(),
            cancellationToken);

    public async Task<bool> IsPhoneTakenAsync(string phone, CancellationToken cancellationToken = default)
        => await _dbSet.AnyAsync(
            u => u.PhoneNumber == phone,
            cancellationToken);

    public async Task<User?> GetByEmailOrPhoneAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var lower = identifier.Trim().ToLowerInvariant();
        // Email addresses contain '@'; phone numbers do not
        return identifier.Contains('@')
            ? await _dbSet.FirstOrDefaultAsync(
                u => u.Email != null && u.Email.ToLower() == lower, cancellationToken)
            : await _dbSet.FirstOrDefaultAsync(
                u => u.PhoneNumber == identifier.Trim(), cancellationToken);
    }

    public async Task<User?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
        => await _dbSet.FirstOrDefaultAsync(
            u => u.RefreshToken == refreshToken,
            cancellationToken);
}
