using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Branch;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly IShipmentDataService _data;

    public App(IServiceProvider services, IShipmentDataService data)
    {
        InitializeComponent();
        _services = services;
        _data = data;
        _data.SessionExpired += () => MainThread.BeginInvokeOnMainThread(EndExpiredSession);
    }

    public static App Instance => (App)Current!;

    private void EndExpiredSession()
    {
        // Parallel calls can each report the same 401 (the dashboard makes four): only the first one swaps the root.
        if (_data.CurrentUser is null) return;

        // Shell may still be switching to a page it has just built, whose first load got the 401. Replacing the root
        // at that moment crashes Android ("No view found for ... ShellItemRenderer"), so wait for the page to load.
        if (Shell.Current?.CurrentPage is { IsLoaded: false } page)
        {
            void OnLoaded(object? sender, EventArgs e)
            {
                page.Loaded -= OnLoaded;
                page.Dispatcher.Dispatch(EndExpiredSession);
            }

            page.Loaded += OnLoaded;
            return;
        }

        ShowSignIn("Session expired. Please sign in again.");
    }

    // The app starts on the sign-in page. After a successful sign-in the window root becomes AppShell.
    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Here rather than in the constructor: the device's theme is known once the platform is up.
        ThemeService.Start(this);
        return new Window(SignInRoot(null)) { Title = AppConstants.AppName, Width = 1100, Height = 780 };
    }

    public void ShowMain() => SetRoot(_services.GetRequiredService<AppShell>());

    /// <summary>Sign out, or any 401 from the API, ends up here: the Shell is discarded and sign-in is the root again.</summary>
    public void ShowSignIn(string? message = null)
    {
        _data.SignOut();
        WeakReferenceMessenger.Default.Reset();
        _services.GetRequiredService<DispatchBagViewModel>().Reset();
        SetRoot(SignInRoot(message));
    }

    private Page SignInRoot(string? message)
    {
        var page = _services.GetRequiredService<SignInPage>();
        if (message is not null) ((SignInViewModel)page.BindingContext).ShowMessage(message);
        return new NavigationPage(page);
    }

    private void SetRoot(Page page)
    {
        if (Windows.Count > 0) Windows[0].Page = page;
    }
}
