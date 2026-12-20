using ApexPost.Branch.Services;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // The data service is created ONCE, here, and handed to every page. Week 8 changes this one line to ApiShipmentDataService.
        Data = new InMemoryShipmentDataService();
        Platform = new PlatformInfo();
        Data.SessionExpired += () => MainThread.BeginInvokeOnMainThread(() => ShowSignIn("Session expired. Please sign in again."));
    }

    public IShipmentDataService Data { get; }
    public IPlatformInfo Platform { get; }

    public static App Instance => (App)Current!;

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new NavigationPage(new SignInPage(Data)))
        {
            Title = AppConstants.AppName,
            Width = 1100,
            Height = 780,
        };

    /// <summary>Week 7 navigation: swap the window's root page. Week 8 swaps between SignInPage and AppShell instead.</summary>
    public void ShowMain() => SetRoot(new NavigationPage(new DashboardPage(Data)));

    public void ShowSignIn(string? message = null)
    {
        Data.SignOut();
        SetRoot(new NavigationPage(new SignInPage(Data, message)));
    }

    private void SetRoot(Page page)
    {
        if (Windows.Count > 0)
        {
            Windows[0].Page = page;
        }
    }
}
