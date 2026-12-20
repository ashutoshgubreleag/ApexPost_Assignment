using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentEditPage : ContentPage
{
    // Edit receives its ViewModel through the constructor; the flyout's "New Shipment" uses the parameterless one.
    public ShipmentEditPage(ShipmentEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    public ShipmentEditPage()
        : this(new ShipmentEditViewModel(App.Instance.Data))
    {
    }
}
