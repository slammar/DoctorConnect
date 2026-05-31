namespace DoctorConnect.Application.Interfaces;

/// <summary>
/// Abstracts password hashing so the Application layer stays independent
/// of the concrete bcrypt implementation in Infrastructure.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Hashes a plain-text password. Uses bcrypt with cost factor 12.</summary>
    string Hash(string plainTextPassword);

    /// <summary>Constant-time comparison of a plain-text password against a stored hash.</summary>
    bool Verify(string plainTextPassword, string storedHash);
}
