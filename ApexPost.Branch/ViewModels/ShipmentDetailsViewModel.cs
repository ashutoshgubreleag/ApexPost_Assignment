using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Branch.Views;

namespace ApexPost.Branch.ViewModels;

public sealed class ShipmentDetailsViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private Shipment _shipment;
    private bool _isOverview = true;
    private string _scansMessage = string.Empty;
    private bool _scansLoaded;

    // The selected shipment arrives through the constructor (no Shell query parameters).
    public ShipmentDetailsViewModel(IShipmentDataService data, Shipment shipment)
    {
        _data = data;
        _shipment = shipment;
        RefreshCommand = Command(RefreshAsync);
        ShowOverviewCommand = new RelayCommand(() => IsOverview = true);
        ShowScansCommand = new AsyncRelayCommand(ShowScansAsync);
        EditCommand = new AsyncRelayCommand(() => Nav.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(_data, Shipment, pushed: true))));
        DataEvents.ShipmentsChanged += () => RefreshCommand.Execute(null);
        RefreshCommand.Execute(null);
    }

    public Shipment Shipment { get => _shipment; private set => SetProperty(ref _shipment, value); }

    /// <summary>Content switching: the page shows OverviewView when true and ScanHistoryView when false.</summary>
    public bool IsOverview
    {
        get => _isOverview;
        private set
        {
            if (SetProperty(ref _isOverview, value)) OnPropertyChanged(nameof(IsScans));
        }
    }

    public bool IsScans => !IsOverview;
    public ObservableCollection<Scan> Scans { get; } = [];
    public string ScansMessage { get => _scansMessage; private set => SetProperty(ref _scansMessage, value); }

    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand ShowOverviewCommand { get; }
    public AsyncRelayCommand ShowScansCommand { get; }
    public AsyncRelayCommand EditCommand { get; }

    private async Task RefreshAsync()
    {
        Shipment = await _data.GetShipmentAsync(Shipment.TrackingNumber);
        _scansLoaded = false;
        if (IsScans) await LoadScansAsync();
    }

    private async Task ShowScansAsync()
    {
        IsOverview = false;
        if (!_scansLoaded) await LoadScansAsync();
    }

    private async Task LoadScansAsync()
    {
        try
        {
            var scans = await _data.GetScansAsync(Shipment.TrackingNumber);
            Scans.Clear();
            foreach (var scan in scans) Scans.Add(scan);
            ScansMessage = string.Empty;
            _scansLoaded = true;
        }
        catch (ApiProblem problem)
        {
            // For example 403 for a Courier: the history stays empty and says why.
            ScansMessage = ApiErrorMapper.Describe(problem);
        }
    }
}
