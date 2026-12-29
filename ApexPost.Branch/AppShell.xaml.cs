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
        Routing.RegisterRoute(Routes.Label, typeof(LabelPage));
        Routing.RegisterRoute(Routes.Scanner, typeof(ScannerPage));
        Routing.RegisterRoute(Routes.Intake, typeof(IntakePage));
        Routing.RegisterRoute(Routes.BagSummary, typeof(BagSummaryPage));
        Routing.RegisterRoute(Routes.DispatchBag, typeof(DispatchBagPage));
        Routing.RegisterRoute(Routes.CsvImport, typeof(CsvImportPage));
        Routing.RegisterRoute(Routes.BranchFinder, typeof(BranchFinderPage));
        Routing.RegisterRoute(Routes.DayReport, typeof(DayReportPage));
    }

    public AppShell(ShellViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
