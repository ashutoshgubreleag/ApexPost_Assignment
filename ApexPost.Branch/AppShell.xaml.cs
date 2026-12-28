using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

public partial class AppShell : Shell
{
    // Pages reached by a route come from the container, like the flyout sections.
    static AppShell()
    {
        Routing.RegisterRoute(Routes.ShipmentDetails, typeof(ShipmentDetailsPage));
        Routing.RegisterRoute(Routes.ShipmentEdit, typeof(ShipmentEditPage));
    }

    public AppShell(ShellViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
