using System.Collections.ObjectModel;
using System.Globalization;
using ApexPost.Branch.Messages;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// Create and edit share one ViewModel. The flyout section opens it blank; the "shipment-edit" route passes a mode and a tracking number.
/// </summary>
public sealed partial class ShipmentEditViewModel : ViewModelBase, IQueryAttributable
{
    private readonly IShipmentDataService _data;
    private Shipment? _existing;
    private string _trackingToLoad = string.Empty;
    private bool _pushed;

    public ShipmentEditViewModel(IShipmentDataService data)
    {
        _data = data;
        foreach (var city in AppConstants.Cities) Cities.Add(city);
        Load(null);
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(Routes.Mode, out var mode)) return;
        var trackingNumber = query.TryGetValue(Routes.TrackingNumber, out var value) ? Uri.UnescapeDataString((string)value) : string.Empty;

        _pushed = true;
        IsEdit = (string)mode == Routes.EditMode;
        OnPropertyChanged(nameof(NavigationIcon));
        TrackingNumber = trackingNumber;

        if (!IsEdit) return;
        _trackingToLoad = trackingNumber;
        if (ReloadCommand.CanExecute(null)) ReloadCommand.Execute(null);
    }

    /// <summary>True when the shipment to edit could not be read. A failed save must not offer this: reloading would discard the form.</summary>
    [ObservableProperty]
    public partial bool LoadFailed { get; private set; }

    [RelayCommand]
    private async Task ReloadAsync()
    {
        LoadFailed = false;
        await RunAsync(async () =>
        {
            _existing = await _data.GetShipmentAsync(_trackingToLoad);
            Load(_existing);
        });
        LoadFailed = _existing is null;
        SaveCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    public partial bool IsEdit { get; private set; }

    public string PageTitle => IsEdit ? "Edit shipment" : "New shipment";
    public string NavigationIcon => _pushed ? "back.png" : "menu.png";
    public ObservableCollection<string> Cities { get; } = [];
    public IReadOnlyList<ShipmentStatus> Statuses => ShipmentStatusInfo.All;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string TrackingNumber { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string RecipientName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string RecipientPhone { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Address { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string City { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string WeightText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ShipmentStatus SelectedStatus { get; set; }

    // The API's 400 messages, shown next to the matching field.
    [ObservableProperty]
    public partial string TrackingError { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string NameError { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string PhoneError { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string AddressError { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string CityError { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string WeightError { get; private set; } = string.Empty;

    // Simple form validation: required fields filled. Ranges and formats are the API's job.
    // An edit cannot be saved before the shipment has been read.
    private bool CanSave() =>
        !IsBusy && (!IsEdit || _existing is not null) &&
        (IsEdit || !string.IsNullOrWhiteSpace(TrackingNumber))
        && !string.IsNullOrWhiteSpace(RecipientName) && !string.IsNullOrWhiteSpace(RecipientPhone)
        && !string.IsNullOrWhiteSpace(Address) && !string.IsNullOrWhiteSpace(City) && !string.IsNullOrWhiteSpace(WeightText);

    private void Load(Shipment? shipment)
    {
        TrackingNumber = shipment?.TrackingNumber ?? string.Empty;
        RecipientName = shipment?.RecipientName ?? string.Empty;
        RecipientPhone = shipment?.RecipientPhone ?? string.Empty;
        Address = shipment?.Address ?? string.Empty;
        WeightText = shipment is null ? string.Empty : shipment.WeightKg.ToString("0.00", CultureInfo.InvariantCulture);
        SelectedStatus = shipment?.Status ?? ShipmentStatus.Created;
        // The live data holds cities that are not in the stock list: make sure the picker can show the shipment's own city.
        if (!string.IsNullOrEmpty(shipment?.City) && !Cities.Contains(shipment.City)) Cities.Add(shipment.City);
        City = shipment?.City ?? string.Empty;
        ClearFieldErrors();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private Task SaveAsync() => RunAsync(SaveShipmentAsync);

    private bool CanDelete() => _existing is not null && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private Task DeleteAsync() => RunAsync(DeleteShipmentAsync);

    [RelayCommand]
    private Task CancelAsync() => LeaveAsync();

    private async Task SaveShipmentAsync()
    {
        ClearFieldErrors();
        var isNew = !IsEdit;
        var draft = new Shipment
        {
            TrackingNumber = TrackingNumber.Trim(),
            RecipientName = RecipientName,
            RecipientPhone = RecipientPhone,
            Address = Address,
            City = City,
            WeightKg = ParseWeight(WeightText),
        };

        if (!IsEdit)
        {
            await _data.CreateShipmentAsync(draft);
        }
        else
        {
            await _data.UpdateShipmentAsync(draft);
            if (SelectedStatus != _existing!.Status)
            {
                try
                {
                    await _data.UpdateStatusAsync(draft.TrackingNumber, SelectedStatus);
                }
                catch (ApiProblem)
                {
                    // The details were saved; only the status change was refused. Tell the list to reload, then show why.
                    WeakReferenceMessenger.Default.Send(new ShipmentsChangedMessage());
                    throw;
                }
            }
        }

        WeakReferenceMessenger.Default.Send(new ShipmentsChangedMessage());
        if (!IsEdit) Load(null);

        // Opened from a scan that found nothing: the new shipment's details take this page's place.
        if (_pushed && draft.TrackingNumber.Length > 0 && isNew)
            await Nav.GoToAsync($"../{Routes.ShipmentDetails}", (Routes.TrackingNumber, draft.TrackingNumber));
        else
            await LeaveAsync();
    }

    private async Task DeleteShipmentAsync()
    {
        if (_existing is null) return;
        var confirmed = await Nav.ConfirmAsync("Delete shipment", $"Delete {_existing.TrackingNumber}? This cannot be undone.", "Delete", "Keep");
        if (!confirmed) return;

        await _data.DeleteShipmentAsync(_existing.TrackingNumber);
        WeakReferenceMessenger.Default.Send(new ShipmentsChangedMessage());
        await Nav.PopToRootAsync();
    }

    private Task LeaveAsync() => _pushed ? Nav.GoToAsync("..") : Nav.GoToAsync("//shipments");

    protected override void OnProblem(ApiProblem problem)
    {
        // A 400 carries one message list per field; show each next to its own field.
        foreach (var (field, messages) in problem.FieldErrors)
        {
            var text = string.Join(" ", messages);
            switch (field.ToLowerInvariant())
            {
                case "trackingnumber": TrackingError = text; break;
                case "recipientname": NameError = text; break;
                case "recipientphone": PhoneError = text; break;
                case "address": AddressError = text; break;
                case "city": CityError = text; break;
                case "weightkg": WeightError = text; break;
                default: ErrorMessage += " " + text; break;
            }
        }
    }

    private void ClearFieldErrors() =>
        TrackingError = NameError = PhoneError = AddressError = CityError = WeightError = string.Empty;

    private static decimal ParseWeight(string text) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var v) || decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out v) ? v : 0;

    protected override void OnBusyChanged()
    {
        SaveCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
    }
}
