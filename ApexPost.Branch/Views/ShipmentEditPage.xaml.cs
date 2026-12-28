using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentEditPage : ContentPage
{
    // Used both as the flyout's "New Shipment" section and as the "shipment-edit" route.
    public ShipmentEditPage(ShipmentEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(viewModel.NavigationIcon)) ShowIcon(viewModel.NavigationIcon);
        };
        ShowIcon(viewModel.NavigationIcon);
    }

    // The route parameters arrive after the page is built. Android redraws the toolbar icon only for a new
    // BackButtonBehavior, not when a bound IconOverride changes.
    private void ShowIcon(string icon) =>
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { IconOverride = icon });
}
