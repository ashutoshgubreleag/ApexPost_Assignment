namespace ApexPost.Branch.Services;

/// <summary>Constants used from XAML through {x:Static}.</summary>
public static class AppConstants
{
    public const string AppName = "ApexPost Branch";
    public const int PageSize = 8;
    public const string WeightFormat = "{0:0.00} kg";

    /// <summary>Cities offered by the City pickers. The API has no branch list, so a city stands in for a branch (see MAUI-DESIGN.md).</summary>
    public static string[] Cities { get; } = ["Pune", "Mumbai", "Delhi", "Bengaluru", "Hyderabad", "Chennai"];
}
