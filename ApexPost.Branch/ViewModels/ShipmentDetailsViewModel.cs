using System.Collections.ObjectModel;
using ApexPost.Branch.Messages;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Branch.ViewModels;

public sealed partial class ShipmentDetailsViewModel : ViewModelBase, IQueryAttributable
{
    private readonly IShipmentDataService _data;
    private string _trackingNumber = string.Empty;
    private bool _scansLoaded;

    public ShipmentDetailsViewModel(IShipmentDataService data)
    {
        _data = data;
        IsOverview = true;
        WeakReferenceMessenger.Default.Register<ShipmentDetailsViewModel, ShipmentsChangedMessage>(this, static (viewModel, _) => viewModel.Reload());
    }

    // The route carries only the tracking number; the shipment itself is read from the API.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(Routes.TrackingNumber, out var value)) return;
        _trackingNumber = Uri.UnescapeDataString((string)value);
        Reload();
    }

    /// <summary>Null until the first load succeeds: the page shows nothing about a shipment it has not read.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasShipment))]
    [NotifyCanExecuteChangedFor(nameof(EditCommand))]
    public partial Shipment? Shipment { get; private set; }

    public bool HasShipment => Shipment is not null;

    /// <summary>Content switching: the page shows OverviewView when true and ScanHistoryView when false.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsScans))]
    public partial bool IsOverview { get; private set; }

    public bool IsScans => !IsOverview;
    public ObservableCollection<Scan> Scans { get; } = [];

    [ObservableProperty]
    public partial string ScansMessage { get; private set; } = string.Empty;

    private void Reload()
    {
        if (RefreshCommand.CanExecute(null)) RefreshCommand.Execute(null);
    }

    [RelayCommand]
    private Task RefreshAsync() => RunAsync(async () =>
    {
        Shipment = await _data.GetShipmentAsync(_trackingNumber);
        _scansLoaded = false;
        if (IsScans) await LoadScansAsync();
    });

    [RelayCommand]
    private void ShowOverview() => IsOverview = true;

    [RelayCommand]
    private async Task ShowScansAsync()
    {
        IsOverview = false;
        if (!_scansLoaded) await LoadScansAsync();
    }

    [RelayCommand(CanExecute = nameof(HasShipment))]
    private Task EditAsync() =>
        Nav.GoToAsync(Routes.ShipmentEdit, (Routes.TrackingNumber, _trackingNumber), (Routes.Mode, Routes.EditMode));

    private async Task LoadScansAsync()
    {
        try
        {
            var scans = await _data.GetScansAsync(_trackingNumber);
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
