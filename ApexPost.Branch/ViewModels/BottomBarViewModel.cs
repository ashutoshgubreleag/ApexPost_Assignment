using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>Behind the floating bottom bar. Tapping the tab you are already on does nothing (no repeat navigation).</summary>
public sealed class BottomBarViewModel : ObservableObject
{
    private string _activeRoute = string.Empty;

    public BottomBarViewModel() => NavigateCommand = new AsyncRelayCommand(NavigateAsync);

    public string ActiveRoute { get => _activeRoute; set => SetProperty(ref _activeRoute, value); }

    public AsyncRelayCommand NavigateCommand { get; }

    private async Task NavigateAsync(object? parameter)
    {
        if (parameter is not string route || route == ActiveRoute) return;
        await Nav.GoToAsync("//" + route);
    }
}
