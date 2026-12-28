using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Models;

public enum CsvRowState { Ready, Invalid, Sending, Created, Failed }

/// <summary>One data line of an imported file: what was read, why it cannot be sent, and what the API answered.</summary>
public sealed partial class CsvRow : ObservableObject
{
    public required int LineNumber { get; init; }
    public required Shipment Shipment { get; init; }

    [ObservableProperty]
    public partial CsvRowState State { get; set; }

    /// <summary>Why the row is invalid, or the result of sending it.</summary>
    [ObservableProperty]
    public partial string Detail { get; set; } = string.Empty;

    public string Title => $"Line {LineNumber}: {(Shipment.TrackingNumber.Length > 0 ? Shipment.TrackingNumber : "(no tracking number)")}";
    public string Summary => $"{Shipment.RecipientName}, {Shipment.City}";
}

/// <summary>A heading of the preview list and the rows under it.</summary>
public sealed class CsvRowGroup(string name, IEnumerable<CsvRow> rows) : List<CsvRow>(rows)
{
    public string Title => $"{name} ({Count})";
}
