using ApexPost.Branch.Messages;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Branch.ViewModels;

public sealed partial class DashboardViewModel : ScanHostViewModel
{
    private readonly IShipmentDataService _data;

    public DashboardViewModel(IShipmentDataService data, ShipmentFinder finder) : base(finder)
    {
        _data = data;
        Today = InTransit = Delivered = Failed = "–";
        WeakReferenceMessenger.Default.Register<DashboardViewModel, ShipmentsChangedMessage>(this, static (viewModel, _) => viewModel.Reload());
        Reload();
    }

    public string Greeting => $"Hello, {_data.CurrentUser?.UserName}";

    [ObservableProperty]
    public partial string Today { get; private set; }

    [ObservableProperty]
    public partial string InTransit { get; private set; }

    [ObservableProperty]
    public partial string Delivered { get; private set; }

    [ObservableProperty]
    public partial string Failed { get; private set; }

    // Execute does not ask CanExecute by itself: ask, so a load that is already running is not started twice.
    private void Reload()
    {
        if (LoadCommand.CanExecute(null)) LoadCommand.Execute(null);
    }

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var summary = await _data.GetSummaryAsync();
        Today = summary.Today.ToString();
        InTransit = summary.InTransit.ToString();
        Delivered = summary.Delivered.ToString();
        Failed = summary.Failed.ToString();
    });

    [RelayCommand]
    private Task ShipmentsAsync() => Nav.GoToAsync("//shipments");

    [RelayCommand]
    private Task NewShipmentAsync() => Nav.GoToAsync("//newshipment");

    [RelayCommand]
    private Task SettingsAsync() => Nav.GoToAsync("//settings");
}
