using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.Views;

public partial class ShipmentListPage : ContentPage
{
    private readonly IShipmentDataService _data;
    private readonly ObservableCollection<Shipment> _items = [];
    private ShipmentStatus? _status;
    private int _page = 1;
    private int _totalPages = 1;

    public ShipmentListPage(IShipmentDataService data)
    {
        InitializeComponent();
        _data = data;
        List.ItemsSource = _items;
        PaintChips();
    }

    // Reloads every time the page is shown, so a save or delete on a later page is visible on return.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (Busy.IsRunning) return;
        Busy.IsVisible = Busy.IsRunning = true;
        ErrorText.IsVisible = RetryButton.IsVisible = false;
        try
        {
            var result = await _data.GetShipmentsAsync(SearchEntry.Text, _status, null, _page, AppConstants.PageSize);
            _page = result.Page;
            _totalPages = result.TotalPages;
            _items.Clear();
            foreach (var shipment in result.Items) _items.Add(shipment);
            PageText.Text = $"Page {result.Page} of {result.TotalPages} · {result.TotalCount} shipments";
        }
        catch (ApiProblem problem)
        {
            ErrorText.Text = ApiErrorMapper.Describe(problem);
            ErrorText.IsVisible = true;
            RetryButton.IsVisible = problem.IsNetwork;
        }
        finally
        {
            Busy.IsVisible = Busy.IsRunning = false;
            PrevButton.IsEnabled = _page > 1;
            NextButton.IsEnabled = _page < _totalPages;
        }
    }

    private async void OnSearchCompleted(object? sender, EventArgs e)
    {
        _page = 1;
        await LoadAsync();
    }

    private async void OnChipClicked(object? sender, EventArgs e)
    {
        var id = ((Button)sender!).ClassId;
        _status = Enum.TryParse<ShipmentStatus>(id, out var status) ? status : null;
        _page = 1;
        PaintChips();
        await LoadAsync();
    }

    private async void OnPrevClicked(object? sender, EventArgs e)
    {
        _page--;
        await LoadAsync();
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        _page++;
        await LoadAsync();
    }

    private async void OnRetryClicked(object? sender, EventArgs e) => await LoadAsync();

    private async void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Shipment shipment) return;
        List.SelectedItem = null;
        await Navigation.PushAsync(new ShipmentDetailsPage(_data, shipment));
    }

    private async void OnNewClicked(object? sender, EventArgs e) => await Navigation.PushAsync(new ShipmentEditPage(_data, null));

    /// <summary>Visual only: the selected chip is filled with its colour.</summary>
    private void PaintChips()
    {
        foreach (var chip in new[] { ChipAll, ChipCreated, ChipPickedUp, ChipInTransit, ChipOut, ChipDelivered, ChipFailed })
        {
            var selected = (_status?.ToString() ?? string.Empty) == chip.ClassId;
            var color = Enum.TryParse<ShipmentStatus>(chip.ClassId, out var s) ? ShipmentStatusInfo.ColorFor(s) : (Color)Application.Current!.Resources["Primary"];
            chip.BackgroundColor = selected ? color : Colors.Transparent;
            chip.TextColor = selected ? Colors.White : color;
            chip.BorderColor = color;
        }
    }
}
