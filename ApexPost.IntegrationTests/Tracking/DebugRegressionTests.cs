using ApexPost.IntegrationTests;
using ApexPost.Models.Domain;
using ApexPost.Repositories.Queries;
using ApexPost.Services.Abstractions;
using ApexPost.Services.Tracking;
using ApexPost.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ApexPost.IntegrationTests.Tracking;

/// <summary>
/// Regression tests for the two Week 6 debugging investigations (DEBUGGING-LOG.md): a batch uploaded
/// out of order must still end in the right status, and listing shipments must not query once per row.
/// </summary>
public sealed class DebugRegressionTests(TrackingDatabaseFixture fixture) : IClassFixture<TrackingDatabaseFixture>
{
    private static readonly DateTimeOffset Start = new(2026, 10, 25, 1, 0, 0, TimeSpan.Zero);

    private ServiceHarness Harness => fixture.Harness;

    private async Task<string> CreateAsync(string city)
    {
        var tn = fixture.NextTrackingNumber();
        using var scope = Harness.NewScope();
        await scope.ServiceProvider.GetRequiredService<IShipmentTrackingService>().CreateAsync(
            new CreateTrackedShipmentCommand(tn, new ShipmentDetails("Test Recipient", "+61 400 000 111", "1 Test Street", city, 2.5m)),
            CancellationToken.None);
        return tn;
    }

    private async Task UploadAsync(string tn, params ScanInput[] scans)
    {
        using var scope = Harness.NewScope();
        await scope.ServiceProvider.GetRequiredService<IShipmentTrackingService>().UploadScansAsync(tn, scans, CancellationToken.None);
    }

    private static ScanInput Scan(ScanType type, int minute, string? signature = null) =>
        new(Guid.NewGuid(), type, "Melbourne Depot", Start.AddMinutes(minute), signature);

    [Fact]
    public async Task UploadScans_BatchListedNewestFirst_StillEndsDelivered()
    {
        // Arrange: a courier handset that was offline uploads its queue newest first
        var tn = await CreateAsync("Status-Order-Test");
        await UploadAsync(tn, Scan(ScanType.PickedUp, 0), Scan(ScanType.Arrived, 10));

        // Act
        await UploadAsync(tn, Scan(ScanType.Delivered, 40, "Test Recipient"), Scan(ScanType.OutForDelivery, 30));

        // Assert
        using var scope = Harness.NewScope();
        var shipment = await scope.ServiceProvider.GetRequiredService<IShipmentTrackingService>().GetAsync(tn, CancellationToken.None);
        Assert.Equal(TrackingStatus.Delivered, shipment.Status);
    }

    [Fact]
    public async Task ListAsync_FiveShipments_UsesAtMostTwoQueries()
    {
        // Arrange
        const string city = "N-Plus-One-Test";
        for (var i = 0; i < 5; i++)
        {
            await CreateAsync(city);
        }

        var recorder = new CommandRecorder();
        await using var db = Harness.Database.NewContext(recorder);

        // Act
        var page = await new TrackingQueries(db).ListAsync(new TrackingListQuery(1, 10, null, city), CancellationToken.None);

        // Assert: one count and one page, however many rows come back
        Assert.Equal(5, page.Items.Count);
        Assert.InRange(recorder.Commands.Count, 1, 2);
    }
}
