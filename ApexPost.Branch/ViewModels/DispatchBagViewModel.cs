using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The bag being packed: what is in it, how full it is, and the ways to fill it.</summary>
public sealed partial class DispatchBagViewModel : ViewModelBase
{
    private readonly BagPacker _packer;

    public DispatchBagViewModel(BagPacker packer)
    {
        _packer = packer;
        Bag.Limit = AppSettings.BagLimit;
        Bag.Items.CollectionChanged += (_, _) => Refresh();
    }

    public DispatchBag Bag { get; } = new();

    public IReadOnlyList<BagGroup> Groups =>
        Bag.Items.GroupBy(item => item.City).OrderBy(group => group.Key).Select(group => new BagGroup(group.Key, group)).ToList();

    public string CountText => $"{Bag.Items.Count} of {Bag.Limit} parcels";
    public string WeightText => $"{Bag.TotalWeightKg:0.00} kg";
    public double Fill => Bag.Limit == 0 ? 0 : (double)Bag.Items.Count / Bag.Limit;
    private bool HasItems => Bag.Items.Count > 0;

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ManualText { get; set; } = TrackingNumbers.Prefix;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddManualCommand))]
    public partial bool IsManualValid { get; set; }

    /// <summary>The next person to sign in starts with an empty bag.</summary>
    public void Reset()
    {
        Bag.Clear();
        Message = string.Empty;
        ManualText = TrackingNumbers.Prefix;
    }

    /// <summary>The limit is set on the Settings page, so read it again each time the page shows.</summary>
    [RelayCommand]
    private void Appearing()
    {
        Bag.Limit = AppSettings.BagLimit;
        // A new bag does not keep the last bag's message.
        if (Bag.StartedAt is null) Message = string.Empty;
        Refresh();
    }

    [RelayCommand]
    private Task ScanAsync()
    {
        Message = string.Empty;
        return Nav.GoToAsync(Routes.Scanner, (Routes.Purpose, Routes.BagPurpose), (Routes.Bag, Bag));
    }

    [RelayCommand(CanExecute = nameof(IsManualValid))]
    private async Task AddManualAsync()
    {
        var (added, message) = await _packer.AddAsync(Bag, ManualText);
        Message = message;
        if (added) ManualText = TrackingNumbers.Prefix;
    }

    [RelayCommand]
    private void Remove(BagItem item)
    {
        Bag.Items.Remove(item);
        Message = $"Removed {item.TrackingNumber}.";
    }

    [RelayCommand(CanExecute = nameof(HasItems))]
    private Task CloseBagAsync()
    {
        Bag.EndedAt = DateTimeOffset.Now;
        return Nav.GoToAsync(Routes.BagSummary, (Routes.Bag, Bag));
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(Groups));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(WeightText));
        OnPropertyChanged(nameof(Fill));
        CloseBagCommand.NotifyCanExecuteChanged();
    }
}
