namespace ApexPost.Branch.Services;

/// <summary>
/// Thin wrapper over Shell.Current so ViewModels can navigate without touching pages.
/// Absolute routes ("//shipments") switch flyout sections; registered routes open above the current section.
/// </summary>
public static class Nav
{
    public static Task GoToAsync(string route) => Shell.Current.GoToAsync(route);

    /// <summary>Opens a registered route. The parameters are single-use: Shell does not apply them again on the way back.</summary>
    public static Task GoToAsync(string route, params (string Name, object Value)[] parameters)
    {
        var query = new ShellNavigationQueryParameters();
        foreach (var (name, value) in parameters) query.Add(name, value);
        return Shell.Current.GoToAsync(route, query);
    }

    public static Task AlertAsync(string title, string message) => Shell.Current.DisplayAlertAsync(title, message, "OK");

    public static Task PopToRootAsync() => Shell.Current.Navigation.PopToRootAsync();

    public static Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, accept, cancel);
}
