using ApexPost.Branch.Resources.Styles;

namespace ApexPost.Branch.Services;

/// <summary>What the user chose in Settings. System follows the device.</summary>
public enum ThemeMode
{
    System,
    Light,
    Dark,
}

/// <summary>
/// Keeps the colour dictionary in step with the chosen mode. The choice is stored in Preferences.
/// Every theme colour in the XAML is a DynamicResource, so the UI follows as soon as the dictionary is swapped.
/// </summary>
public static class ThemeService
{
    private const string PreferenceKey = "theme-mode";

    public static ThemeMode Mode { get; private set; }

    /// <summary>Restores the stored mode and starts following the device. Safe to call again for a new window.</summary>
    public static void Start(Application app)
    {
        app.RequestedThemeChanged -= OnRequestedThemeChanged;
        app.RequestedThemeChanged += OnRequestedThemeChanged;

        var stored = Preferences.Default.Get(PreferenceKey, nameof(ThemeMode.System));
        Show(app, Enum.TryParse<ThemeMode>(stored, out var mode) ? mode : ThemeMode.System);
    }

    public static void Apply(ThemeMode mode)
    {
        var app = Application.Current ?? throw new InvalidOperationException("No application.");
        Preferences.Default.Set(PreferenceKey, mode.ToString());
        Show(app, mode);
    }

    private static void Show(Application app, ThemeMode mode)
    {
        Mode = mode;
        // Unspecified hands the choice back to the device, so RequestedTheme reports the device's theme again.
        app.UserAppTheme = mode switch
        {
            ThemeMode.Light => AppTheme.Light,
            ThemeMode.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified,
        };
        UseDictionary(app, app.RequestedTheme == AppTheme.Dark);
    }

    private static void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        if (sender is Application app) UseDictionary(app, e.RequestedTheme == AppTheme.Dark);
    }

    private static void UseDictionary(Application app, bool dark)
    {
        var merged = app.Resources.MergedDictionaries;
        var current = merged.FirstOrDefault(d => d is LightTheme or DarkTheme);
        if (current is not null && current is DarkTheme == dark) return;
        if (current is not null) merged.Remove(current);
        merged.Add(dark ? new DarkTheme() : new LightTheme());
    }
}
