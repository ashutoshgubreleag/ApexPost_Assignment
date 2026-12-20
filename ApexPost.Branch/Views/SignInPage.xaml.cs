using ApexPost.Branch.Services;

namespace ApexPost.Branch.Views;

// Week 7: code-behind is allowed. Week 8 moves everything below InitializeComponent into SignInViewModel.
public partial class SignInPage : ContentPage
{
    private readonly IShipmentDataService _data;

    public SignInPage(IShipmentDataService data, string? message = null)
    {
        InitializeComponent();
        _data = data;
        if (message is not null) ShowMessage(message);
#if DEBUG
        CourierButton.IsVisible = true;
#endif
    }

    private void OnFieldChanged(object? sender, TextChangedEventArgs e) =>
        SignInButton.IsEnabled = !string.IsNullOrWhiteSpace(UserName.Text) && !string.IsNullOrEmpty(Password.Text);

    private void OnUserNameCompleted(object? sender, EventArgs e) => Password.Focus();

    private async void OnSignInClicked(object? sender, EventArgs e) => await RunAsync(() => _data.SignInAsync(UserName.Text.Trim(), Password.Text));

    private async void OnCourierClicked(object? sender, EventArgs e) => await RunAsync(_data.SignInAsDevCourierAsync);

    private async Task RunAsync(Func<Task<Models.UserSession>> signIn)
    {
        if (Busy.IsRunning) return;
        SetBusy(true);
        try
        {
            await signIn();
            App.Instance.ShowMain();
        }
        catch (ApiProblem problem)
        {
            ShowMessage(problem.Status == 401 ? "Wrong user name or password." : ApiErrorMapper.Describe(problem));
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        Busy.IsVisible = Busy.IsRunning = busy;
        SignInButton.IsEnabled = !busy && !string.IsNullOrWhiteSpace(UserName.Text) && !string.IsNullOrEmpty(Password.Text);
    }

    private void ShowMessage(string text)
    {
        Message.Text = text;
        Message.IsVisible = true;
    }
}
