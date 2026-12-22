namespace ApexPost.Branch.Services;

/// <summary>
/// Thin wrapper over Shell.Current so ViewModels can navigate without touching pages.
/// Absolute routes ("//shipments") switch flyout sections; PushAsync/PopAsync move on the stack above the current section.
/// </summary>
public static class Nav
{
    public static Task GoToAsync(string route) => Shell.Current.GoToAsync(route);

    public static Task PushAsync(Page page) => Shell.Current.Navigation.PushAsync(page);

    public static Task PopAsync() => Shell.Current.Navigation.PopAsync();

    public static Task PopToRootAsync() => Shell.Current.Navigation.PopToRootAsync();

    public static Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, accept, cancel);
}

/// <summary>Raised after any create, edit or delete, so screens that show shipments reload from the API.</summary>
public static class DataEvents
{
    public static event Action? ShipmentsChanged;

    public static void RaiseShipmentsChanged() => ShipmentsChanged?.Invoke();

    /// <summary>Drops every subscriber. Called when the user signs out and the old screens are discarded.</summary>
    public static void Reset() => ShipmentsChanged = null;
}
