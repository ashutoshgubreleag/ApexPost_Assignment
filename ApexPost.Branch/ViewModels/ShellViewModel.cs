using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>Feeds the flyout header: who is signed in.</summary>
public sealed class ShellViewModel(IShipmentDataService data)
{
    public string UserName => data.CurrentUser?.UserName ?? string.Empty;
    public string Role => data.CurrentUser?.Role ?? string.Empty;
}
