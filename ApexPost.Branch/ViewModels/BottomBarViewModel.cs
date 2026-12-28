using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Behind the floating bottom bar. Tapping the tab you are already on does nothing (no repeat navigation).</summary>
public sealed partial class BottomBarViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string ActiveRoute { get; set; } = string.Empty;

    [RelayCommand]
    private async Task NavigateAsync(string? route)
    {
        if (route is null || route == ActiveRoute) return;
        await Nav.GoToAsync("//" + route);
    }

    [RelayCommand]
    private Task ScanAsync() => Nav.GoToAsync(Routes.Scanner, (Routes.Purpose, Routes.FindPurpose));
}
