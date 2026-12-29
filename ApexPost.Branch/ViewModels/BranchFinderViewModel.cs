using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The branches, nearest first once a position is known. Without one they are listed by name.</summary>
public sealed partial class BranchFinderViewModel(BranchCatalog catalog, IPermissionService permissions, LocationService locations) : ViewModelBase
{
    private IReadOnlyList<BranchInfo> _branches = [];
    private bool _started;

    public ObservableCollection<BranchDistance> Branches { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial BranchDistance? Selected { get; set; }

    public bool HasSelection => Selected is not null;

    [ObservableProperty]
    public partial string LocationInfo { get; private set; } = string.Empty;

    /// <summary>Location is asked for here because finding the nearest branch is what this page is opened for.</summary>
    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (_started) return;
        _started = true;

        await RunAsync(async () =>
        {
            _branches = await catalog.LoadAsync();
            Show(null);
        });
        await LocateCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task LocateAsync()
    {
        if (!await permissions.EnsureAsync(AppPermission.Location))
        {
            LocationInfo = "Location access is off. Branches are listed by name.";
            return;
        }

        LocationInfo = "Finding your position...";
        var (fix, message) = await locations.GetAsync(GeolocationAccuracy.Medium);
        if (fix is null)
        {
            // An earlier fix, if there is one, stays on screen.
            LocationInfo = Branches.Any(b => b.Metres is not null) ? message : $"{message} Branches are listed by name.";
            return;
        }

        Show(new Location(fix.Latitude, fix.Longitude));
        LocationInfo = $"Nearest first. {message}";
    }

    private void Show(Location? here)
    {
        var selected = Selected?.Branch;
        var list = _branches.Select(b => new BranchDistance(b, here is null
            ? null
            : Location.CalculateDistance(here, new Location(b.Latitude, b.Longitude), DistanceUnits.Kilometers) * 1000));

        Branches.Clear();
        foreach (var item in list.OrderBy(b => b.Metres ?? 0).ThenBy(b => b.Branch.Name)) Branches.Add(item);
        Selected = Branches.FirstOrDefault(b => b.Branch == selected);
    }
}
