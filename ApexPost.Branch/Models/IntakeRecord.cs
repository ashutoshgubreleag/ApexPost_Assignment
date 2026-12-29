namespace ApexPost.Branch.Models;

public enum ParcelCondition { Good, Damaged, Wet, Opened }

public sealed record GeoFix(double Latitude, double Longitude, double? AccuracyMetres, double FixSeconds);

/// <summary>What the branch recorded on receiving a parcel. Kept on this device: the API has nowhere to put it.</summary>
public sealed record IntakeRecord(
    string TrackingNumber,
    ParcelCondition Condition,
    string Notes,
    string? PhotoFile,
    GeoFix? Location,
    DateTimeOffset ReceivedAt,
    string ReceivedBy)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime ReceivedLocal => ReceivedAt.LocalDateTime;

    [System.Text.Json.Serialization.JsonIgnore]
    public string PhotoAnswer => PhotoFile is null ? "no" : "yes";
}
