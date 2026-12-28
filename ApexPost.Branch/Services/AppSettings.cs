namespace ApexPost.Branch.Services;

/// <summary>Limits and defaults in one place. The photo and location values are provisional until measured on a phone.</summary>
public static class AppSettings
{
    public const float PhotoMaxDimension = 1600;
    public const float PhotoJpegQuality = 0.8f;
    public const int LocationTimeoutSeconds = 15;
    public const int NotesMaxLength = 500;
}
