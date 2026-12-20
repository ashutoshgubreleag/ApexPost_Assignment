using System.Windows.Input;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;

namespace ApexPost.Branch.ViewModels;

/// <summary>One status filter chip. "All" has a null status.</summary>
public sealed class StatusChip(ShipmentStatus? status, string text, ICommand command) : ObservableObject
{
    private bool _isSelected;

    public ShipmentStatus? Status { get; } = status;
    public string Text { get; } = text;
    public ICommand Command { get; } = command;

    public Color Accent { get; } = status is null ? Color.FromArgb("#0B5FFF") : ShipmentStatusInfo.ColorFor(status.Value);

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (!SetProperty(ref _isSelected, value)) return;
            OnPropertyChanged(nameof(Fill));
            OnPropertyChanged(nameof(Foreground));
        }
    }

    public Color Fill => IsSelected ? Accent : Colors.Transparent;
    public Color Foreground => IsSelected ? Colors.White : Accent;
}
