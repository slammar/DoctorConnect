namespace DoctorConnect.Application.Interfaces;

public interface IDataProtectionService
{
    string Encrypt(string plainText);
    string? TryDecrypt(string cipherText);
}
