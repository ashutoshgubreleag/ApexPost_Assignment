using System.Collections.ObjectModel;
using System.Globalization;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>Create and edit share one ViewModel. <c>pushed</c> is true when the page sits on the stack above the list (edit).</summary>
public sealed class ShipmentEditViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly Shipment? _existing;
    private readonly bool _pushed;
    private string _trackingNumber = string.Empty, _recipientName = string.Empty, _recipientPhone = string.Empty;
    private string _address = string.Empty, _city = string.Empty, _weightText = string.Empty;
    private ShipmentStatus _status;
    private string _trackingError = string.Empty, _nameError = string.Empty, _phoneError = string.Empty;
    private string _addressError = string.Empty, _cityError = string.Empty, _weightError = string.Empty;

    public ShipmentEditViewModel(IShipmentDataService data, Shipment? existing = null, bool pushed = false)
    {
        _data = data;
        _existing = existing;
        _pushed = pushed;
        foreach (var city in AppConstants.Cities) Cities.Add(city);
        SaveCommand = Command(SaveAsync, CanSave);
        CancelCommand = new AsyncRelayCommand(LeaveAsync);
        DeleteCommand = Command(DeleteAsync, () => IsEdit);
        Load(existing);
    }

    public bool IsEdit => _existing is not null;
    public string PageTitle => IsEdit ? "Edit shipment" : "New shipment";
    public string NavigationIcon => _pushed ? "back.png" : "menu.png";
    public ObservableCollection<string> Cities { get; } = [];
    public IReadOnlyList<ShipmentStatus> Statuses => ShipmentStatusInfo.All;

    public string TrackingNumber { get => _trackingNumber; set => Set(ref _trackingNumber, value); }
    public string RecipientName { get => _recipientName; set => Set(ref _recipientName, value); }
    public string RecipientPhone { get => _recipientPhone; set => Set(ref _recipientPhone, value); }
    public string Address { get => _address; set => Set(ref _address, value); }
    public string City { get => _city; set => Set(ref _city, value); }
    public string WeightText { get => _weightText; set => Set(ref _weightText, value); }
    public ShipmentStatus SelectedStatus { get => _status; set => SetProperty(ref _status, value); }

    // The API's 400 messages, shown next to the matching field.
    public string TrackingError { get => _trackingError; private set => SetProperty(ref _trackingError, value); }
    public string NameError { get => _nameError; private set => SetProperty(ref _nameError, value); }
    public string PhoneError { get => _phoneError; private set => SetProperty(ref _phoneError, value); }
    public string AddressError { get => _addressError; private set => SetProperty(ref _addressError, value); }
    public string CityError { get => _cityError; private set => SetProperty(ref _cityError, value); }
    public string WeightError { get => _weightError; private set => SetProperty(ref _weightError, value); }

    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand CancelCommand { get; }
    public AsyncRelayCommand DeleteCommand { get; }

    private bool Set(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        var changed = SetProperty(ref field, value, name);
        if (changed) SaveCommand.RaiseCanExecuteChanged();
        return changed;
    }

    // Simple form validation: required fields filled. Ranges and formats are the API's job.
    private bool CanSave() =>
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

    private async Task SaveAsync()
    {
        ClearFieldErrors();
        var draft = new Shipment
        {
            TrackingNumber = TrackingNumber.Trim(),
            RecipientName = RecipientName,
            RecipientPhone = RecipientPhone,
            Address = Address,
            City = City,
            WeightKg = ParseWeight(WeightText),
        };

        if (_existing is null)
        {
            await _data.CreateShipmentAsync(draft);
        }
        else
        {
            await _data.UpdateShipmentAsync(draft);
            if (SelectedStatus != _existing.Status)
            {
                try
                {
                    await _data.UpdateStatusAsync(draft.TrackingNumber, SelectedStatus);
                }
                catch (ApiProblem)
                {
                    // The details were saved; only the status change was refused. Tell the list to reload, then show why.
                    DataEvents.RaiseShipmentsChanged();
                    throw;
                }
            }
        }

        DataEvents.RaiseShipmentsChanged();
        if (!IsEdit) Load(null);
        await LeaveAsync();
    }

    private async Task DeleteAsync()
    {
        if (_existing is null) return;
        var confirmed = await Nav.ConfirmAsync("Delete shipment", $"Delete {_existing.TrackingNumber}? This cannot be undone.", "Delete", "Keep");
        if (!confirmed) return;

        await _data.DeleteShipmentAsync(_existing.TrackingNumber);
        DataEvents.RaiseShipmentsChanged();
        await Nav.PopToRootAsync();
    }

    private Task LeaveAsync() => _pushed ? Nav.PopAsync() : Nav.GoToAsync("//shipments");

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

    protected override void OnBusyChanged() => DeleteCommand.RaiseCanExecuteChanged();
}
