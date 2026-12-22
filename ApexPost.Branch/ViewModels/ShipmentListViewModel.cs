using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Branch.Views;

namespace ApexPost.Branch.ViewModels;

public sealed class ShipmentListViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private string _searchText = string.Empty;
    private string _pageText = string.Empty;
    private ShipmentStatus? _statusFilter;
    private Shipment? _selected;
    private int _page = 1;
    private int _totalPages = 1;
    private bool _isEmpty;

    public ShipmentListViewModel(IShipmentDataService data)
    {
        _data = data;
        LoadCommand = Command(LoadAsync);
        SearchCommand = Command(() =>
        {
            _page = 1;
            return LoadAsync();
        });
        NextCommand = Command(() =>
        {
            _page++;
            return LoadAsync();
        }, () => _page < _totalPages && !IsBusy);
        PreviousCommand = Command(() =>
        {
            _page--;
            return LoadAsync();
        }, () => _page > 1 && !IsBusy);
        FilterCommand = new RelayCommand(o => ApplyFilter((StatusChip)o!));
        OpenCommand = new AsyncRelayCommand(OpenAsync);
        NewCommand = new AsyncRelayCommand(() => Nav.GoToAsync("//newshipment"));

        Chips.Add(new StatusChip(null, "All", FilterCommand) { IsSelected = true });
        foreach (var status in ShipmentStatusInfo.All)
        {
            Chips.Add(new StatusChip(status, ShipmentStatusInfo.Display(status), FilterCommand));
        }

        DataEvents.ShipmentsChanged += () => LoadCommand.Execute(null);
        LoadCommand.Execute(null);
    }

    public ObservableCollection<Shipment> Items { get; } = [];
    public ObservableCollection<StatusChip> Chips { get; } = [];

    public string SearchText { get => _searchText; set => SetProperty(ref _searchText, value); }
    public string PageText { get => _pageText; private set => SetProperty(ref _pageText, value); }

    /// <summary>Two-way bound to the CollectionView so the highlight can be cleared after a tap.</summary>
    public Shipment? Selected { get => _selected; set => SetProperty(ref _selected, value); }

    /// <summary>True only after a successful load returned nothing.</summary>
    public bool IsEmpty { get => _isEmpty; private set => SetProperty(ref _isEmpty, value); }

    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand NextCommand { get; }
    public AsyncRelayCommand PreviousCommand { get; }
    public RelayCommand FilterCommand { get; }
    public AsyncRelayCommand OpenCommand { get; }
    public AsyncRelayCommand NewCommand { get; }

    private async Task LoadAsync()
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

    private void ApplyFilter(StatusChip chip)
    {
        foreach (var other in Chips) other.IsSelected = other == chip;
        _statusFilter = chip.Status;
        _page = 1;
        LoadCommand.Execute(null);
    }

    // Item tap: CollectionView.SelectionChangedCommand passes the tapped shipment here (no code-behind event).
    private async Task OpenAsync(object? parameter)
    {
        if (parameter is not Shipment shipment) return;
        Selected = null;
        await Nav.PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(_data, shipment)));
    }

    private void RaisePagingChanged()
    {
        NextCommand.RaiseCanExecuteChanged();
        PreviousCommand.RaiseCanExecuteChanged();
    }

    protected override void OnBusyChanged() => RaisePagingChanged();
}
