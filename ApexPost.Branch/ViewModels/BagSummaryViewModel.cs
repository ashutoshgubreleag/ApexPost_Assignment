using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed record CityTotal(string City, int Count);

/// <summary>The closed bag: totals, parcels per city, and starting the next one.</summary>
public sealed partial class BagSummaryViewModel : ViewModelBase, IQueryAttributable
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Items))]
    [NotifyPropertyChangedFor(nameof(TotalsText))]
    [NotifyPropertyChangedFor(nameof(Cities))]
    public partial DispatchBag? Bag { get; private set; }

    public IReadOnlyList<BagItem> Items => Bag?.Items.ToList() ?? [];
    public string TotalsText => Bag is null ? string.Empty : $"{Bag.Items.Count} parcels, {Bag.TotalWeightKg:0.00} kg";
    public IReadOnlyList<CityTotal> Cities =>
        Items.GroupBy(item => item.City).OrderBy(group => group.Key).Select(group => new CityTotal(group.Key, group.Count())).ToList();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(Routes.Bag, out var bag)) Bag = (DispatchBag)bag;
    }

    [RelayCommand]
    private async Task NewBagAsync()
    {
        if (!await Nav.ConfirmAsync("Start a new bag", "This empties the current bag.", "Empty it", "Keep it")) return;
        Bag?.Items.Clear();
        await Nav.GoToAsync("..");
    }
}
