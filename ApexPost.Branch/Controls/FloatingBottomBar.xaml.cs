using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Controls;

/// <summary>Set <see cref="ActiveRoute"/> (for example "shipments") on each page; the bar highlights it and ignores taps on it.</summary>
public partial class FloatingBottomBar : ContentView
{
    public static readonly BindableProperty ActiveRouteProperty = BindableProperty.Create(
        nameof(ActiveRoute), typeof(string), typeof(FloatingBottomBar), string.Empty,
        propertyChanged: (bindable, _, newValue) => ((FloatingBottomBar)bindable)._viewModel.ActiveRoute = (string)newValue);

    private readonly BottomBarViewModel _viewModel = new();

    public FloatingBottomBar()
    {
        InitializeComponent();
        BindingContext = _viewModel;
    }

    public string ActiveRoute
    {
        get => (string)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }
}
