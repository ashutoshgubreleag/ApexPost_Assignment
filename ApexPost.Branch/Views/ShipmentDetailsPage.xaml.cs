using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentDetailsPage : ContentPage
{
    // Shell hands the route's query parameters to the BindingContext (IQueryAttributable).
    public ShipmentDetailsPage(ShipmentDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
