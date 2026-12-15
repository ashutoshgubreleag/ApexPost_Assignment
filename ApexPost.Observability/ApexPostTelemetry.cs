using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ApexPost.Observability;

/// <summary>ApexPost's own trace source and business metrics (the "custom span" and "custom metric").</summary>
public static class ApexPostTelemetry
{
    public const string SourceName = "ApexPost";

    public static readonly ActivitySource Activity = new(SourceName);

    private static readonly Meter Meter = new(SourceName);

    public static readonly Counter<long> ScansUploaded =
        Meter.CreateCounter<long>("apexpost.scans.uploaded", "{scan}", "Scans accepted from couriers.");

    public static readonly Histogram<int> ScanBatchSize =
        Meter.CreateHistogram<int>("apexpost.scans.batch_size", "{scan}", "Scans received per upload request.");
}
