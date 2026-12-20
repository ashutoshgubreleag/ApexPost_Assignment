using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentListPage : ContentPage
{
    public ShipmentListPage()
    {
        InitializeComponent();
        BindingContext = new ShipmentListViewModel(App.Instance.Data);
    }
}
