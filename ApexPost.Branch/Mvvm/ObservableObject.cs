using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ApexPost.Branch.Mvvm;

/// <summary>Our own INotifyPropertyChanged base (no MVVM library). ViewModels derive from it and call <see cref="SetProperty{T}"/>.</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    /// <summary>Stores the value and raises PropertyChanged only when it really changed. Returns true when it did.</summary>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
