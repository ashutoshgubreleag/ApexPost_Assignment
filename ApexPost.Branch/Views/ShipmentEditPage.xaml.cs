using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.Views;

// Week 7: code-behind is allowed. Week 8 moves the state and the commands into ShipmentEditViewModel.
public partial class ShipmentEditPage : ContentPage
{
    private readonly IShipmentDataService _data;
    private readonly Shipment? _existing;

    public ShipmentEditPage(IShipmentDataService data, Shipment? existing)
    {
        InitializeComponent();
        _data = data;
        _existing = existing;
        StatusPicker.ItemsSource = ShipmentStatusInfo.All.ToList();

        if (existing is null)
        {
            Title = "New shipment";
            return;
        }

        Title = "Edit shipment";
        TrackingEntry.Text = existing.TrackingNumber;
        TrackingEntry.IsEnabled = false;
        NameEntry.Text = existing.RecipientName;
        PhoneEntry.Text = existing.RecipientPhone;
        AddressEntry.Text = existing.Address;
        CityPicker.SelectedItem = existing.City;
        WeightEntry.Text = existing.WeightKg.ToString("0.00");
        StatusPicker.SelectedItem = existing.Status;
        StatusBox.IsVisible = true;
        DeleteButton.IsVisible = true;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (Busy.IsRunning) return;
        ClearErrors();
        if (!decimal.TryParse(WeightEntry.Text, out var weight)) weight = 0;
        var draft = new Shipment
        {
            TrackingNumber = (TrackingEntry.Text ?? string.Empty).Trim(),
            RecipientName = NameEntry.Text ?? string.Empty,
            RecipientPhone = PhoneEntry.Text ?? string.Empty,
            Address = AddressEntry.Text ?? string.Empty,
            City = CityPicker.SelectedItem as string ?? string.Empty,
            WeightKg = weight,
        };

        SetBusy(true);
        try
        {
            if (_existing is null)
            {
                await _data.CreateShipmentAsync(draft);
            }
            else
            {
                await _data.UpdateShipmentAsync(draft);
                if (StatusPicker.SelectedItem is ShipmentStatus status && status != _existing.Status)
                {
                    await _data.UpdateStatusAsync(draft.TrackingNumber, status);
                }
            }

            await Navigation.PopAsync();
        }
        catch (ApiProblem problem)
        {
            ShowProblem(problem);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await Navigation.PopAsync();

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_existing is null || Busy.IsRunning) return;
        var ok = await DisplayAlert("Delete shipment", $"Delete {_existing.TrackingNumber}? This cannot be undone.", "Delete", "Keep");
        if (!ok) return;

        SetBusy(true);
        try
        {
            await _data.DeleteShipmentAsync(_existing.TrackingNumber);
            // Week 7 stack: list > details > edit. Leave both the edit and the (now deleted) details page.
            await Navigation.PopAsync();
            await Navigation.PopAsync();
        }
        catch (ApiProblem problem)
        {
            ShowProblem(problem);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ShowProblem(ApiProblem problem)
    {
        FormError.Text = ApiErrorMapper.Describe(problem);
        FormError.IsVisible = true;

        // A 400 carries one message list per field; show each next to its own field.
        foreach (var (field, messages) in problem.FieldErrors)
        {
            var label = field.ToLowerInvariant() switch
            {
                "trackingnumber" => TrackingError,
                "recipientname" => NameError,
                "recipientphone" => PhoneError,
                "address" => AddressError,
                "city" => CityError,
                "weightkg" => WeightError,
                _ => null,
            };
            if (label is null)
            {
                FormError.Text += " " + string.Join(" ", messages);
                continue;
            }

            label.Text = string.Join(" ", messages);
            label.IsVisible = true;
        }
    }

    private void ClearErrors()
    {
        FormError.IsVisible = false;
        foreach (var label in new[] { TrackingError, NameError, PhoneError, AddressError, CityError, WeightError })
        {
            label.IsVisible = false;
            label.Text = string.Empty;
        }
    }

    private void SetBusy(bool busy)
    {
        Busy.IsVisible = Busy.IsRunning = busy;
        SaveButton.IsEnabled = DeleteButton.IsEnabled = !busy;
    }
}
