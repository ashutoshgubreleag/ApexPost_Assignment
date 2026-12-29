using System.Collections.ObjectModel;

namespace ApexPost.Branch.Models;

public sealed record BagItem(string TrackingNumber, string RecipientName, string City, decimal WeightKg);

/// <summary>The bag's parcels for one city, as the dispatch bag list shows them.</summary>
public sealed class BagGroup(string city, IEnumerable<BagItem> items) : List<BagItem>(items)
{
    public string City { get; } = city;
    public string Title => $"{City} ({Count})";
}

/// <summary>Parcels being packed for one dispatch. Held in memory; the API has nowhere to put it.</summary>
public sealed class DispatchBag
{
    public ObservableCollection<BagItem> Items { get; } = [];
    public int Limit { get; set; }

    /// <summary>When the first parcel went in, and when the bag was closed.</summary>
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public int DuplicatesRejected { get; set; }

    /// <summary>Empties the bag for the next dispatch.</summary>
    public void Clear()
    {
        StartedAt = EndedAt = null;
        DuplicatesRejected = 0;
        Items.Clear();
    }

    public bool IsFull => Items.Count >= Limit;
    public decimal TotalWeightKg => Items.Sum(item => item.WeightKg);
    public bool Contains(string trackingNumber) => Items.Any(item => item.TrackingNumber == trackingNumber);
}
