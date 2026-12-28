namespace ApexPost.Branch.Services;

/// <summary>Limits and defaults in one place. The photo and location values are provisional until measured on a phone.</summary>
public static class AppSettings
{
    public const float PhotoMaxDimension = 1600;
    public const float PhotoJpegQuality = 0.8f;
    public const int LocationTimeoutSeconds = 15;
    public const int NotesMaxLength = 500;

    /// <summary>Most data rows accepted from one CSV file.</summary>
    public const int MaxCsvRows = 200;

    public const int DefaultBagLimit = 10;
    public const int MaxBagLimit = 50;

    /// <summary>Most parcels in one dispatch bag. Set on the Settings page and remembered.</summary>
    public static int BagLimit
    {
        get => Preferences.Default.Get("bag-limit", DefaultBagLimit);
        set => Preferences.Default.Set("bag-limit", Math.Clamp(value, 1, MaxBagLimit));
    }
}
