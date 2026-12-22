using System.Collections;

namespace ApexPost.Branch.Controls;

public partial class ScanHistoryView : ContentView
{
    public static readonly BindableProperty ScansProperty = BindableProperty.Create(nameof(Scans), typeof(IEnumerable), typeof(ScanHistoryView));
    public static readonly BindableProperty MessageProperty = BindableProperty.Create(nameof(Message), typeof(string), typeof(ScanHistoryView), string.Empty);

    public ScanHistoryView() => InitializeComponent();

    public IEnumerable? Scans { get => (IEnumerable?)GetValue(ScansProperty); set => SetValue(ScansProperty, value); }
    public string Message { get => (string)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
}
