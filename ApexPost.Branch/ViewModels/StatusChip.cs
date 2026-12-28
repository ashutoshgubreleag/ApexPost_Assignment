using System.Windows.Input;
using ApexPost.Branch.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.ViewModels;

/// <summary>One status filter chip. "All" has a null status.</summary>
public sealed partial class StatusChip(ShipmentStatus? status, string text, ICommand command) : ObservableObject
{
    public ShipmentStatus? Status { get; } = status;
    public string Text { get; } = text;
    public ICommand Command { get; } = command;

    public Color Accent { get; } = status is null ? Color.FromArgb("#0B5FFF") : ShipmentStatusInfo.ColorFor(status.Value);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Fill), nameof(Foreground))]
    public partial bool IsSelected { get; set; }

    public Color Fill => IsSelected ? Accent : Colors.Transparent;
    public Color Foreground => IsSelected ? Colors.White : Accent;
}
