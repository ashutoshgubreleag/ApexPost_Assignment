namespace ApexPost.Branch.Services;

/// <summary>Registered Shell routes and the names of their query parameters. Flyout sections are declared in AppShell.xaml.</summary>
public static class Routes
{
    public const string ShipmentDetails = "shipment-details";
    public const string ShipmentEdit = "shipment-edit";
    public const string Label = "label";
    public const string Intake = "intake";
    public const string DispatchBag = "dispatch-bag";
    public const string BagSummary = "bag-summary";
    public const string Bag = "bag";
    public const string CsvImport = "csv-import";
    public const string BranchFinder = "branch-finder";
    public const string DayReport = "day-report";
    public const string Scanner = "scanner";

    public const string TrackingNumber = "trackingNumber";
    public const string Mode = "mode";
    public const string EditMode = "edit";
    public const string NewMode = "new";

    // The scanner is opened with a purpose and returns ".." with what it read and that same purpose.
    public const string Purpose = "purpose";
    public const string Scanned = "scanned";
    public const string FindPurpose = "find";
    public const string IntakePurpose = "intake";
    public const string BagPurpose = "bag";
}
