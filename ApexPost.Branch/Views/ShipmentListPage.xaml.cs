using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentListPage : ContentPage
{
    public ShipmentListPage(ShipmentListViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
