using System.Security.Cryptography;
using System.Text;

namespace ApexPost.Courier.Offline.Infrastructure.Security;

/// <summary>Encrypts single text fields before they are written to the local database.</summary>
public interface IFieldProtector
{
    string? Protect(string? plainText);

    string? Unprotect(string? storedText);
}

/// <summary>
/// AES-256-GCM, a fresh random nonce per value, stored as <c>enc:v1:base64(nonce|tag|cipher)</c>.
/// Couchbase Lite Community cannot encrypt the database file, so the personal fields are encrypted one by one.
/// The key is supplied by the platform's secure store and is never written next to the data.
/// </summary>
public sealed class AesGcmFieldProtector : IFieldProtector
{
    public const int KeyLength = 32;
    public const string Prefix = "enc:v1:";

    private const int NonceLength = 12;
    private const int TagLength = 16;
    private readonly byte[] _key;

    public AesGcmFieldProtector(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != KeyLength)
        {
            throw new ArgumentException($"The key must be {KeyLength} bytes.", nameof(key));
        }

        _key = [.. key];
    }

    public string? Protect(string? plainText)
    {
        if (plainText is null)
        {
            return null;
        }

        var plain = Encoding.UTF8.GetBytes(plainText);
        var output = new byte[NonceLength + TagLength + plain.Length];
        var nonce = output.AsSpan(0, NonceLength);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagLength);
        aes.Encrypt(nonce, plain, output.AsSpan(NonceLength + TagLength), output.AsSpan(NonceLength, TagLength));
        return Prefix + Convert.ToBase64String(output);
    }

    public string? Unprotect(string? storedText)
    {
        // Values written before this change have no prefix and are returned as they are.
        if (storedText is null || !storedText.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return storedText;
        }

        var data = Convert.FromBase64String(storedText[Prefix.Length..]);
        var plain = new byte[data.Length - NonceLength - TagLength];
        using var aes = new AesGcm(_key, TagLength);
        aes.Decrypt(data.AsSpan(0, NonceLength), data.AsSpan(NonceLength + TagLength), data.AsSpan(NonceLength, TagLength), plain);
        return Encoding.UTF8.GetString(plain);
    }
}
