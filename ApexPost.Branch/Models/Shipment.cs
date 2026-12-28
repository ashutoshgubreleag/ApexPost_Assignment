namespace ApexPost.Branch.Models;

/// <summary>A shipment as the app sees it (flattened from the API's nested recipient).</summary>
public sealed class Shipment
{
    public string TrackingNumber { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal WeightKg { get; set; }
    public ShipmentStatus Status { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTime CreatedLocal => CreatedAtUtc.LocalDateTime;

    public Shipment Clone() => (Shipment)MemberwiseClone();
}

/// <summary>One scan event in a shipment's history.</summary>
public sealed class Scan
{
    public Guid ScanId { get; set; }
    public string ScanType { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTimeOffset ScannedAtUtc { get; set; }
    public string? RecipientSignatureName { get; set; }

    public string When => ScannedAtUtc.ToLocalTime().ToString("dd MMM yyyy, HH:mm");
}

/// <summary>One page of shipments.</summary>
public sealed record ShipmentPage(IReadOnlyList<Shipment> Items, int Page, int PageSize, int TotalCount, int TotalPages);

/// <summary>The four dashboard totals.</summary>
public sealed record ShipmentSummary(int Today, int InTransit, int Delivered, int Failed);

/// <summary>Who is signed in. Held in memory only.</summary>
public sealed record UserSession(string UserName, string Role);
