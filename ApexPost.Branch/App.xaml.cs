using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

public partial class App : Application
{
    /// <summary>
    /// The one line that picks the back end. It is created ONCE here and handed to every ViewModel.
    /// Swap between <c>new InMemoryShipmentDataService()</c> (Week 7) and the live API: no page or ViewModel changes.
    /// </summary>
    private static IShipmentDataService CreateDataService(IPlatformInfo platform) => new ApiShipmentDataService(platform.ApiBaseAddress);

    public App()
    {
        InitializeComponent();
        Platform = new PlatformInfo();
        Data = CreateDataService(Platform);
        Data.SessionExpired += () => MainThread.BeginInvokeOnMainThread(() => ShowSignIn("Session expired. Please sign in again."));
    }

    public IShipmentDataService Data { get; }
    public IPlatformInfo Platform { get; }

    public static App Instance => (App)Current!;

    // The app starts on the sign-in page. After a successful sign-in the window root becomes AppShell.
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(SignInRoot(null)) { Title = AppConstants.AppName, Width = 1100, Height = 780 };

    public void ShowMain() => SetRoot(new AppShell(Data));

    /// <summary>Sign out, or any 401 from the API, ends up here: the Shell is discarded and sign-in is the root again.</summary>
    public void ShowSignIn(string? message = null)
    {
        Data.SignOut();
        DataEvents.Reset();
        SetRoot(SignInRoot(message));
    }

    private Page SignInRoot(string? message) => new NavigationPage(new SignInPage(new SignInViewModel(Data, message)));

    private void SetRoot(Page page)
    {
        if (Windows.Count > 0) Windows[0].Page = page;
    }
}
