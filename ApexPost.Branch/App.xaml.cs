namespace ApexPost.Branch;

public partial class App : Application
{
    public App() => InitializeComponent();

    // Scaffold only: replaced by SignInPage in Week 7.
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new ContentPage { Content = new Label { Text = "ApexPost Branch", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center } });
}
