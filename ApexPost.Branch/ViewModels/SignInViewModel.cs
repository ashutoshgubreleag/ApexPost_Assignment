using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class SignInViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private string _userName = string.Empty;
    private string _password = string.Empty;

    public SignInViewModel(IShipmentDataService data, string? message = null)
    {
        _data = data;
        SignInCommand = Command(SignInAsync, CanSignIn);
        CourierCommand = Command(CourierAsync);
        if (message is not null) ErrorMessage = message;
    }

    public string UserName
    {
        get => _userName;
        set
        {
            if (SetProperty(ref _userName, value)) SignInCommand.RaiseCanExecuteChanged();
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            if (SetProperty(ref _password, value)) SignInCommand.RaiseCanExecuteChanged();
        }
    }

    public AsyncRelayCommand SignInCommand { get; }
    public AsyncRelayCommand CourierCommand { get; }

    /// <summary>The Courier shortcut uses the API's Development-only token endpoint, so it is shown in Debug builds only.</summary>
    public bool ShowDevSignIn =>
#if DEBUG
        true;
#else
        false;
#endif

    // Simple form validation: both fields filled. The API stays the final judge.
    private bool CanSignIn() => !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrEmpty(Password);

    private async Task SignInAsync()
    {
        await _data.SignInAsync(UserName.Trim(), Password);
        App.Instance.ShowMain();
    }

    private async Task CourierAsync()
    {
        await _data.SignInAsDevCourierAsync();
        App.Instance.ShowMain();
    }

    protected override void OnProblem(ApiProblem problem)
    {
        if (problem.Status == 401) ErrorMessage = "Wrong user name or password.";
    }

    protected override void OnBusyChanged() => SignInCommand.RaiseCanExecuteChanged();
}
