using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Converters;

/// <summary>ShipmentStatus to readable text ("OutForDelivery" becomes "Out for delivery").</summary>
public sealed class StatusToTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is ShipmentStatus status ? ShipmentStatusInfo.Display(status) : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
