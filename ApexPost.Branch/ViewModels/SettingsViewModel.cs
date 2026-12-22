using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private bool _isDark = ThemeService.IsDark;

    public SettingsViewModel(IShipmentDataService data)
    {
        _data = data;
        SignOutCommand = new RelayCommand(() => App.Instance.ShowSignIn());
    }

    /// <summary>Two-way bound to the Switch: setting it swaps the theme dictionary at once.</summary>
    public bool IsDark
    {
        get => _isDark;
        set
        {
            if (SetProperty(ref _isDark, value)) ThemeService.Apply(value);
        }
    }

    public string UserName => _data.CurrentUser?.UserName ?? string.Empty;
    public string Role => _data.CurrentUser?.Role ?? string.Empty;
    public string Platform => App.Instance.Platform.PlatformName;
    public string ApiAddress => _data is InMemoryShipmentDataService ? "In-memory sample data (no network)" : App.Instance.Platform.ApiBaseAddress.ToString();

    public RelayCommand SignOutCommand { get; }
    public RelayCommand ExpireSessionCommand => new(() => (_data as ApiShipmentDataService)?.CorruptTokenForTesting());

    /// <summary>Debug builds only: lets the session-expired path be demonstrated against the live API.</summary>
    public bool ShowDebugTools =>
#if DEBUG
        _data is ApiShipmentDataService;
#else
        false;
#endif
}
