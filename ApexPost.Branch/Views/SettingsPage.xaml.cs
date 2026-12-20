using ApexPost.Branch.Services;

namespace ApexPost.Branch.Views;

public partial class SettingsPage : ContentPage
{
    public SettingsPage(IShipmentDataService data)
    {
        InitializeComponent();
        DarkSwitch.IsToggled = ThemeService.IsDark;
        UserText.Text = data.CurrentUser?.UserName;
        RoleText.Text = data.CurrentUser?.Role;
        PlatformText.Text = App.Instance.Platform.PlatformName;
        ApiText.Text = data is InMemoryShipmentDataService ? "In-memory sample data (no network)" : App.Instance.Platform.ApiBaseAddress.ToString();
    }

    private void OnThemeToggled(object? sender, ToggledEventArgs e) => ThemeService.Apply(e.Value);

    private void OnSignOutClicked(object? sender, EventArgs e) => App.Instance.ShowSignIn();
}
