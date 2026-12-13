using System.Security.Cryptography;
using ApexPost.Courier.Offline.Infrastructure.Security;

namespace ApexPost.Courier.Services;

/// <summary>
/// The key for the encrypted scan fields, kept in the platform secure store (Android Keystore-backed).
/// Fails closed: without a secure store the app does not silently write personal data in plain text.
/// </summary>
internal static class SecureDatabaseKey
{
    private const string Name = "apexpost.scanKey";

    public static byte[] GetOrCreate() =>
        // Run off the UI thread: blocking on SecureStorage there can deadlock.
        Task.Run(async () =>
        {
            var stored = await SecureStorage.Default.GetAsync(Name).ConfigureAwait(false);
            if (stored is not null)
            {
                return Convert.FromBase64String(stored);
            }

            var key = RandomNumberGenerator.GetBytes(AesGcmFieldProtector.KeyLength);
            await SecureStorage.Default.SetAsync(Name, Convert.ToBase64String(key)).ConfigureAwait(false);
            return key;
        }).GetAwaiter().GetResult();
}
