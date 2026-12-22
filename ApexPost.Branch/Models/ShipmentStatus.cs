namespace ApexPost.Branch.Models;

/// <summary>Lifecycle of a shipment. The names match the API's TrackingStatus values exactly.</summary>
public enum ShipmentStatus
{
    Created,
    PickedUp,
    InTransit,
    OutForDelivery,
    Delivered,
    Failed,
}

/// <summary>Display text and badge colours for each status, shared by converters, the markup extension and the badge control.</summary>
public static class ShipmentStatusInfo
{
    /// <summary>Every status, in lifecycle order (used by Pickers and the filter chips).</summary>
    public static IReadOnlyList<ShipmentStatus> All { get; } = Enum.GetValues<ShipmentStatus>();

    public static string Display(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Created => "Booked",
        ShipmentStatus.PickedUp => "Picked up",
        ShipmentStatus.InTransit => "In transit",
        ShipmentStatus.OutForDelivery => "Out for delivery",
        ShipmentStatus.Delivered => "Delivered",
        ShipmentStatus.Failed => "Failed",
        _ => status.ToString(),
    };

    public static Color ColorFor(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Created => Color.FromArgb("#64748B"),
        ShipmentStatus.PickedUp => Color.FromArgb("#0891B2"),
        ShipmentStatus.InTransit => Color.FromArgb("#2563EB"),
        ShipmentStatus.OutForDelivery => Color.FromArgb("#D97706"),
        ShipmentStatus.Delivered => Color.FromArgb("#15803D"),
        ShipmentStatus.Failed => Color.FromArgb("#DC2626"),
        _ => Colors.Gray,
    };
}
