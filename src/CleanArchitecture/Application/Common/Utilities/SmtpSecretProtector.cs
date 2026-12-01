using System.Security.Cryptography;
using System.Text;

namespace CleanArchitecture.Application.Common.Utilities;

public sealed class SmtpSecretProtector(AppSettings appSettings)
{
    private readonly byte[] _key = SHA256.HashData(
        Encoding.UTF8.GetBytes("ardh-smtp-password-v1:" + appSettings.Identity.Key));

    public string Encrypt(string? plain)
    {
        if (string.IsNullOrWhiteSpace(plain)) return string.Empty;
        var nonce = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var bytes = Encoding.UTF8.GetBytes(plain);
        var ciphertext = new byte[bytes.Length];
        try
        {
            using var aes = new AesGcm(_key, 16);
            aes.Encrypt(nonce, bytes, ciphertext, tag);
            return "v1:" + Convert.ToBase64String([.. nonce, .. tag, .. ciphertext]);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public bool TryDecrypt(string? stored, out string plain)
    {
        plain = string.Empty;
        if (string.IsNullOrEmpty(stored)) return true;
        if (!stored.StartsWith("v1:", StringComparison.Ordinal)) return false;
        byte[]? bytes = null;
        try
        {
            var payload = Convert.FromBase64String(stored[3..]);
            if (payload.Length < 28) return false;
            bytes = new byte[payload.Length - 28];
            using var aes = new AesGcm(_key, 16);
            aes.Decrypt(payload.AsSpan(0, 12), payload.AsSpan(28), payload.AsSpan(12, 16), bytes);
            plain = Encoding.UTF8.GetString(bytes);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (bytes != null) CryptographicOperations.ZeroMemory(bytes);
        }
    }
}
