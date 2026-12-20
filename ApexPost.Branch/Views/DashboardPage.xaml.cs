using ApexPost.Branch.Services;

namespace ApexPost.Branch.Views;

public partial class DashboardPage : ContentPage
{
    private readonly IShipmentDataService _data;

    public DashboardPage(IShipmentDataService data)
    {
        InitializeComponent();
        _data = data;
        Greeting.Text = $"Hello, {data.CurrentUser?.UserName}";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async void OnRetryClicked(object? sender, EventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        if (Busy.IsRunning) return;
        Busy.IsVisible = Busy.IsRunning = true;
        ErrorBox.IsVisible = false;
        try
        {
            var summary = await _data.GetSummaryAsync();
            TodayCard.Value = summary.Today.ToString();
            TransitCard.Value = summary.InTransit.ToString();
            DeliveredCard.Value = summary.Delivered.ToString();
            FailedCard.Value = summary.Failed.ToString();
        }
        catch (ApiProblem problem)
        {
            ErrorText.Text = ApiErrorMapper.Describe(problem);
            ErrorBox.IsVisible = true;
        }
        finally
        {
            Busy.IsVisible = Busy.IsRunning = false;
        }
    }

    private async void OnShipmentsClicked(object? sender, EventArgs e) => await Navigation.PushAsync(new ShipmentListPage(_data));
    private async void OnNewClicked(object? sender, EventArgs e) => await Navigation.PushAsync(new ShipmentEditPage(_data, null));
    private async void OnSettingsClicked(object? sender, EventArgs e) => await Navigation.PushAsync(new SettingsPage(_data));
}
