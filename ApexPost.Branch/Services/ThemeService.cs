namespace ApexPost.Branch.Services;

/// <summary>Swaps the light or dark colour dictionary at runtime. Every colour in the XAML is a DynamicResource, so the UI follows at once.</summary>
public static class ThemeService
{
    public static bool IsDark { get; private set; }

    public static void Apply(bool dark)
    {
        var app = Application.Current ?? throw new InvalidOperationException("No application.");
        var merged = app.Resources.MergedDictionaries;
        foreach (var old in merged.Where(d => d is Resources.Themes.LightTheme or Resources.Themes.DarkTheme).ToList())
        {
            merged.Remove(old);
        }

        merged.Add(dark ? new Resources.Themes.DarkTheme() : new Resources.Themes.LightTheme());
        app.UserAppTheme = dark ? AppTheme.Dark : AppTheme.Light;
        IsDark = dark;
    }
}
