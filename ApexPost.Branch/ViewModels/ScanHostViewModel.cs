using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>For the screens that carry the bottom bar: receives what the scanner returns with "..".</summary>
public abstract class ScanHostViewModel(ShipmentFinder finder) : ViewModelBase, IQueryAttributable
{
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(Routes.Scanned, out var value) || !query.TryGetValue(Routes.Purpose, out var purpose)) return;
        if ((string)purpose != Routes.FindPurpose) return;

        // Shell is still finishing the return: navigate again only after it has.
        var trackingNumber = (string)value;
        MainThread.BeginInvokeOnMainThread(async () => await finder.OpenAsync(trackingNumber));
    }
}
