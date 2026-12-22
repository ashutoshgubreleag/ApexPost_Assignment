using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class DashboardViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private string _today = "–", _inTransit = "–", _delivered = "–", _failed = "–";

    public DashboardViewModel(IShipmentDataService data)
    {
        _data = data;
        LoadCommand = Command(LoadAsync);
        ShipmentsCommand = new AsyncRelayCommand(() => Nav.GoToAsync("//shipments"));
        NewShipmentCommand = new AsyncRelayCommand(() => Nav.GoToAsync("//newshipment"));
        SettingsCommand = new AsyncRelayCommand(() => Nav.GoToAsync("//settings"));
        DataEvents.ShipmentsChanged += () => LoadCommand.Execute(null);
        LoadCommand.Execute(null);
    }

    public string Greeting => $"Hello, {_data.CurrentUser?.UserName}";
    public string Today { get => _today; private set => SetProperty(ref _today, value); }
    public string InTransit { get => _inTransit; private set => SetProperty(ref _inTransit, value); }
    public string Delivered { get => _delivered; private set => SetProperty(ref _delivered, value); }
    public string Failed { get => _failed; private set => SetProperty(ref _failed, value); }

    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand ShipmentsCommand { get; }
    public AsyncRelayCommand NewShipmentCommand { get; }
    public AsyncRelayCommand SettingsCommand { get; }

    private async Task LoadAsync()
    {
        var summary = await _data.GetSummaryAsync();
        Today = summary.Today.ToString();
        InTransit = summary.InTransit.ToString();
        Delivered = summary.Delivered.ToString();
        Failed = summary.Failed.ToString();
    }
}
