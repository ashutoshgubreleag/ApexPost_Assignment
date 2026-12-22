using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DashboardPage : ContentPage
{
    // Shell creates root pages from a template, so this one has no parameters.
    public DashboardPage()
    {
        InitializeComponent();
        BindingContext = new DashboardViewModel(App.Instance.Data);
    }
}
