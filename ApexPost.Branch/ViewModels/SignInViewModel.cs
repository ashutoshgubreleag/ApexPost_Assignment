using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class SignInViewModel(IShipmentDataService data) : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string UserName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string Password { get; set; } = string.Empty;

    /// <summary>Why the user is back on this page, for example an expired session.</summary>
    public void ShowMessage(string message) => ErrorMessage = message;

    /// <summary>The Courier shortcut uses the API's Development-only token endpoint, so it is shown in Debug builds only.</summary>
    public bool ShowDevSignIn =>
#if DEBUG
        true;
#else
        false;
#endif

    // Simple form validation: both fields filled. The API stays the final judge.
    private bool CanSignIn() => !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrEmpty(Password);

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private Task SignInAsync() => RunAsync(async () =>
    {
        await data.SignInAsync(UserName.Trim(), Password);
        App.Instance.ShowMain();
    });

    [RelayCommand]
    private Task CourierAsync() => RunAsync(async () =>
    {
        await data.SignInAsDevCourierAsync();
        App.Instance.ShowMain();
    });

    protected override void OnProblem(ApiProblem problem)
    {
        if (problem.Status == 401) ErrorMessage = "Wrong user name or password.";
    }

    protected override void OnBusyChanged() => SignInCommand.NotifyCanExecuteChanged();
}
