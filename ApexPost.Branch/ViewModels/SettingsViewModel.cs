using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class SettingsViewModel : ScanHostViewModel
{
    private readonly IShipmentDataService _data;
    private readonly IPlatformInfo _platform;

    public SettingsViewModel(IShipmentDataService data, IPlatformInfo platform, ShipmentFinder finder) : base(finder)
    {
        _data = data;
        _platform = platform;
        Theme = ThemeService.Mode;
    }

    [ObservableProperty]
    public partial ThemeMode Theme { get; private set; }

    [RelayCommand]
    private void ChooseTheme(ThemeMode mode)
    {
        ThemeService.Apply(mode);
        Theme = mode;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BagLimitText))]
    public partial double BagLimit { get; set; } = AppSettings.BagLimit;

    public string BagLimitText => $"{(int)BagLimit} parcels";
    public double MaxBagLimit => AppSettings.MaxBagLimit;

    partial void OnBagLimitChanged(double value) => AppSettings.BagLimit = (int)value;

    public string UserName => _data.CurrentUser?.UserName ?? string.Empty;
    public string Role => _data.CurrentUser?.Role ?? string.Empty;
    public string Platform => _platform.PlatformName;
    public string ApiAddress => _data is InMemoryShipmentDataService ? "In-memory sample data (no network)" : _platform.ApiBaseAddress.ToString();

    [RelayCommand]
    private void SignOut() => App.Instance.ShowSignIn();

    [RelayCommand]
    private void ExpireSession() => (_data as ApiShipmentDataService)?.CorruptTokenForTesting();

    /// <summary>Debug builds only: lets the session-expired path be demonstrated against the live API.</summary>
    public bool ShowDebugTools =>
#if DEBUG
        _data is ApiShipmentDataService;
#else
        false;
#endif
}
