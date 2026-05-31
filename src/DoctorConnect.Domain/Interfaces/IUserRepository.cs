using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Domain.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> IsEmailTakenAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up a user by phone number (exact match after normalisation).
    /// Used for phone-only patient login and uniqueness checks.
    /// </summary>
    Task<bool> IsPhoneTakenAsync(string phone, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves a login identifier that may be either an email address or a
    /// Tunisian phone number (+216XXXXXXXX). Tries email first, then phone.
    /// </summary>
    Task<User?> GetByEmailOrPhoneAsync(string identifier, CancellationToken cancellationToken = default);

    Task<User?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
}
