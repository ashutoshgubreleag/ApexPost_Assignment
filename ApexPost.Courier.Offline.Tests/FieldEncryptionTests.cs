using System.Security.Cryptography;
using ApexPost.Courier.Offline.Domain;
using ApexPost.Courier.Offline.Infrastructure.Couchbase;
using ApexPost.Courier.Offline.Infrastructure.Security;

namespace ApexPost.Courier.Offline.Tests;

/// <summary>Week 6: personal fields of a scan must not be readable in the local database.</summary>
public sealed class FieldEncryptionTests
{
    private static AesGcmFieldProtector NewProtector() => new(RandomNumberGenerator.GetBytes(AesGcmFieldProtector.KeyLength));

    [Fact]
    public void Protect_RoundTrips_AndHidesThePlainText()
    {
        var protector = NewProtector();

        var stored = protector.Protect("12 Example Street");

        Assert.StartsWith(AesGcmFieldProtector.Prefix, stored, StringComparison.Ordinal);
        Assert.DoesNotContain("Example", stored, StringComparison.Ordinal);
        Assert.Equal("12 Example Street", protector.Unprotect(stored));
    }

    [Fact]
    public void Unprotect_WithAnotherKey_Fails()
    {
        var stored = NewProtector().Protect("secret note");

        Assert.ThrowsAny<CryptographicException>(() => NewProtector().Unprotect(stored));
    }

    [Fact]
    public void Repository_StoresLocationAndNotesEncrypted_AndReadsThemBack()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apexpost-enc-{Guid.NewGuid():N}");
        var scan = ShipmentScan.CreateNew("APX-10000001", ScanType.Pickup, "C-1001", "12 Example Street", DateTimeOffset.UtcNow, "Leave with neighbour");
        try
        {
            using var database = new CourierDatabase(directory);
            var repository = new CouchbaseScanRepository(database, NewProtector());

            repository.Create(scan);

            using var raw = database.Scans.GetDocument(scan.DocumentId)!;
            Assert.DoesNotContain("Example", raw.GetString("location"), StringComparison.Ordinal);
            Assert.DoesNotContain("neighbour", raw.GetString("notes"), StringComparison.Ordinal);
            var read = repository.Get(scan.ScanId)!;
            Assert.Equal("12 Example Street", read.Location);
            Assert.Equal("Leave with neighbour", read.Notes);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
