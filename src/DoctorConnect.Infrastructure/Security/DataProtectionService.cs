using System.Security.Cryptography;
using System.Text;
using DoctorConnect.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace DoctorConnect.Infrastructure.Security;

/// <summary>
/// AES-256-GCM symmetric encryption for sensitive data at rest (medical history).
/// Key is derived from DataProtection:Key in configuration, padded/truncated to 32 bytes.
/// </summary>
public sealed class DataProtectionService : IDataProtectionService
{
    private readonly byte[] _key;

    public DataProtectionService(IConfiguration configuration)
    {
        var raw = configuration["DataProtection:Key"] ?? "DoctorConnect-Default-AES-Key-CHANGE-ME!";
        var keyBytes = Encoding.UTF8.GetBytes(raw);
        // Fixed 32-byte key (AES-256)
        _key = new byte[32];
        Buffer.BlockCopy(keyBytes, 0, _key, 0, Math.Min(keyBytes.Length, 32));
    }

    public string Encrypt(string plainText)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var nonce  = new byte[AesGcm.NonceByteSizes.MaxSize]; // 12 bytes
        var tag    = new byte[AesGcm.TagByteSizes.MaxSize];   // 16 bytes
        var cipher = new byte[plainBytes.Length];

        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
        aes.Encrypt(nonce, plainBytes, cipher, tag);

        // Format: base64(nonce || tag || ciphertext)
        var combined = new byte[nonce.Length + tag.Length + cipher.Length];
        nonce.CopyTo(combined, 0);
        tag.CopyTo(combined, nonce.Length);
        cipher.CopyTo(combined, nonce.Length + tag.Length);

        return Convert.ToBase64String(combined);
    }

    public string? TryDecrypt(string cipherText)
    {
        try
        {
            var combined = Convert.FromBase64String(cipherText);
            var nonceLen = AesGcm.NonceByteSizes.MaxSize;
            var tagLen   = AesGcm.TagByteSizes.MaxSize;

            if (combined.Length <= nonceLen + tagLen) return null;

            var nonce      = combined[..nonceLen];
            var tag        = combined[nonceLen..(nonceLen + tagLen)];
            var cipherBytes = combined[(nonceLen + tagLen)..];
            var plainBytes = new byte[cipherBytes.Length];

            using var aes = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);

            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return null;
        }
    }
}
