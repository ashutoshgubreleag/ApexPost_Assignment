using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch;

public partial class AppShell : Shell
{
    public AppShell(IShipmentDataService data)
    {
        InitializeComponent();
        BindingContext = new ShellViewModel(data);
    }
}
