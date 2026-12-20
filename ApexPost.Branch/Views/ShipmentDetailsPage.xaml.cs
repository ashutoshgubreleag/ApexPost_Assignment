using ApexPost.Branch.Controls;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.Views;

public partial class ShipmentDetailsPage : ContentPage
{
    private readonly IShipmentDataService _data;
    private Shipment _shipment;
    private readonly OverviewView _overview = new();
    private readonly ScanHistoryView _scans = new();
    private bool _scansLoaded;

    public ShipmentDetailsPage(IShipmentDataService data, Shipment shipment)
    {
        InitializeComponent();
        _data = data;
        _shipment = shipment;
        Show(shipment);
        Host.Content = _overview;
        PaintTabs(overviewActive: true);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            Show(_shipment = await _data.GetShipmentAsync(_shipment.TrackingNumber));
            ErrorText.IsVisible = false;
        }
        catch (ApiProblem problem)
        {
            ErrorText.Text = ApiErrorMapper.Describe(problem);
            ErrorText.IsVisible = true;
        }
    }

    private void Show(Shipment shipment)
    {
        TrackingText.Text = shipment.TrackingNumber;
        HeaderBadge.Status = shipment.Status;
        _overview.BindingContext = shipment;
    }

    private void OnOverviewClicked(object? sender, EventArgs e)
    {
        Host.Content = _overview;
        PaintTabs(overviewActive: true);
    }

    private async void OnScansClicked(object? sender, EventArgs e)
    {
        Host.Content = _scans;
        PaintTabs(overviewActive: false);
        if (_scansLoaded) return;
        try
        {
            _scans.Scans = await _data.GetScansAsync(_shipment.TrackingNumber);
            _scans.Message = string.Empty;
            _scansLoaded = true;
        }
        catch (ApiProblem problem)
        {
            _scans.Message = ApiErrorMapper.Describe(problem);
        }
    }

    private async void OnEditClicked(object? sender, EventArgs e) => await Navigation.PushAsync(new ShipmentEditPage(_data, _shipment));

    private void PaintTabs(bool overviewActive)
    {
        var primary = (Color)Application.Current!.Resources["Primary"];
        OverviewTab.BackgroundColor = overviewActive ? primary : Colors.Transparent;
        OverviewTab.TextColor = overviewActive ? Colors.White : primary;
        ScansTab.BackgroundColor = overviewActive ? Colors.Transparent : primary;
        ScansTab.TextColor = overviewActive ? primary : Colors.White;
    }
}
