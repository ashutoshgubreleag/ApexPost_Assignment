using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Feeds the flyout: who is signed in, and the entries that open a registered route.</summary>
public sealed partial class ShellViewModel(IShipmentDataService data)
{
    public string UserName => data.CurrentUser?.UserName ?? string.Empty;
    public string Role => data.CurrentUser?.Role ?? string.Empty;

    [RelayCommand]
    private Task OpenAsync(string route)
    {
        Shell.Current.FlyoutIsPresented = false;
        // Choosing the page already on screen must not stack a second copy.
        return Shell.Current.CurrentState.Location.OriginalString.EndsWith(route, StringComparison.Ordinal) ? Task.CompletedTask : Nav.GoToAsync(route);
    }
}
