using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly IPlatformInfo _platform;

    public SettingsViewModel(IShipmentDataService data, IPlatformInfo platform)
    {
        _data = data;
        _platform = platform;
        IsDark = ThemeService.IsDark;
    }

    /// <summary>Two-way bound to the Switch: setting it swaps the theme dictionary at once.</summary>
    [ObservableProperty]
    public partial bool IsDark { get; set; }

    partial void OnIsDarkChanged(bool value) => ThemeService.Apply(value);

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
