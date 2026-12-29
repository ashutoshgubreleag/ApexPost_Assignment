using System.Collections.ObjectModel;
using ApexPost.Branch.Messages;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Branch.ViewModels;

public sealed partial class ShipmentListViewModel : ScanHostViewModel
{
    private readonly IShipmentDataService _data;
    private ShipmentStatus? _statusFilter;
    private int _page = 1;
    private int _totalPages = 1;

    public ShipmentListViewModel(IShipmentDataService data, ShipmentFinder finder) : base(finder)
    {
        _data = data;

        Chips.Add(new StatusChip(null, "All", FilterCommand) { IsSelected = true });
        foreach (var status in ShipmentStatusInfo.All)
        {
            Chips.Add(new StatusChip(status, ShipmentStatusInfo.Display(status), FilterCommand));
        }

        WeakReferenceMessenger.Default.Register<ShipmentListViewModel, ShipmentsChangedMessage>(this, static (viewModel, _) => viewModel.Reload());
        Reload();
    }

    public ObservableCollection<Shipment> Items { get; } = [];
    public ObservableCollection<StatusChip> Chips { get; } = [];

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PageText { get; private set; } = string.Empty;

    /// <summary>Two-way bound to the CollectionView so the highlight can be cleared after a tap.</summary>
    [ObservableProperty]
    public partial Shipment? Selected { get; set; }

    /// <summary>True only after a successful load returned nothing.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    private void Reload()
    {
        if (LoadCommand.CanExecute(null)) LoadCommand.Execute(null);
    }

    [RelayCommand]
    private Task LoadAsync() => RunAsync(FetchAsync);

    [RelayCommand]
    private Task SearchAsync()
    {
        _page = 1;
        return RunAsync(FetchAsync);
    }

    private bool CanGoNext() => _page < _totalPages && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextAsync()
    {
        _page++;
        return RunAsync(FetchAsync);
    }

    private bool CanGoPrevious() => _page > 1 && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousAsync()
    {
        _page--;
        return RunAsync(FetchAsync);
    }

    [RelayCommand]
    private void Filter(StatusChip? chip)
    {
        if (chip is null) return;
        foreach (var other in Chips) other.IsSelected = other == chip;
        _statusFilter = chip.Status;
        _page = 1;
        Reload();
    }

    // Item tap: CollectionView.SelectionChangedCommand passes the tapped shipment here (no code-behind event).
    [RelayCommand]
    private async Task OpenAsync(Shipment? shipment)
    {
        if (shipment is null) return;
        Selected = null;
        await Nav.GoToAsync(Routes.ShipmentDetails, (Routes.TrackingNumber, shipment.TrackingNumber));
    }

    [RelayCommand]
    private Task NewAsync() => Nav.GoToAsync("//newshipment");

    private async Task FetchAsync()
    {
        IsEmpty = false;
        var result = await _data.GetShipmentsAsync(SearchText, _statusFilter, null, _page, AppConstants.PageSize);
        _page = result.Page;
        _totalPages = result.TotalPages;
        Items.Clear();
        foreach (var shipment in result.Items) Items.Add(shipment);
        PageText = $"Page {result.Page} of {result.TotalPages} · {result.TotalCount} shipments";
        IsEmpty = Items.Count == 0;
        RaisePagingChanged();
    }

    private void RaisePagingChanged()
    {
        NextCommand.NotifyCanExecuteChanged();
        PreviousCommand.NotifyCanExecuteChanged();
    }

    protected override void OnBusyChanged() => RaisePagingChanged();
}
