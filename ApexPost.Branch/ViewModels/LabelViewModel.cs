using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class LabelViewModel(IShipmentDataService data) : ViewModelBase, IQueryAttributable
{
    private string _trackingNumber = string.Empty;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(Routes.TrackingNumber, out var value)) return;
        _trackingNumber = Uri.UnescapeDataString((string)value);
        if (RefreshCommand.CanExecute(null)) RefreshCommand.Execute(null);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasShipment))]
    public partial Shipment? Shipment { get; private set; }

    public bool HasShipment => Shipment is not null;

    [RelayCommand]
    private Task RefreshAsync() => RunAsync(async () => Shipment = await data.GetShipmentAsync(_trackingNumber));
}
