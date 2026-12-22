using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        BindingContext = new SettingsViewModel(App.Instance.Data);
    }
}
