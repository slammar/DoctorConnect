using DoctorConnect.Application.Interfaces;

namespace DoctorConnect.Infrastructure.Auth;

/// <summary>
/// BCrypt-based password hasher with work factor 12.
/// </summary>
public class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string plainTextPassword)
        => BCrypt.Net.BCrypt.HashPassword(plainTextPassword, WorkFactor);

    public bool Verify(string plainTextPassword, string storedHash)
        => BCrypt.Net.BCrypt.Verify(plainTextPassword, storedHash);
}
