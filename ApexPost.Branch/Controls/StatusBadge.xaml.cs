using ApexPost.Branch.Models;

namespace ApexPost.Branch.Controls;

/// <summary>Purely visual: paints the pill when <see cref="Status"/> changes.</summary>
public partial class StatusBadge : ContentView
{
    public static readonly BindableProperty StatusProperty = BindableProperty.Create(
        nameof(Status), typeof(ShipmentStatus), typeof(StatusBadge), ShipmentStatus.Created,
        propertyChanged: (bindable, _, _) => ((StatusBadge)bindable).Paint());

    public StatusBadge()
    {
        InitializeComponent();
        Paint();
    }

    public ShipmentStatus Status
    {
        get => (ShipmentStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    private void Paint()
    {
        Pill.BackgroundColor = ShipmentStatusInfo.ColorFor(Status);
        Caption.Text = ShipmentStatusInfo.Display(Status);
    }
}
