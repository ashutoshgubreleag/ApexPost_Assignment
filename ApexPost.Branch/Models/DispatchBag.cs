using System.Collections.ObjectModel;

namespace ApexPost.Branch.Models;

public sealed record BagItem(string TrackingNumber, string RecipientName, string City, decimal WeightKg);

/// <summary>Parcels being packed for one dispatch. Held in memory; the API has nowhere to put it.</summary>
public sealed class DispatchBag
{
    public ObservableCollection<BagItem> Items { get; } = [];
    public int Limit { get; set; }

    public bool IsFull => Items.Count >= Limit;
    public decimal TotalWeightKg => Items.Sum(item => item.WeightKg);
    public bool Contains(string trackingNumber) => Items.Any(item => item.TrackingNumber == trackingNumber);
}
