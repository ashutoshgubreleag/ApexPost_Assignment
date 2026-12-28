using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>How full a bag is (0 to 1) to a colour: normal, warning from 80%, danger when full.</summary>
public sealed class BagFillToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var fill = value is double number ? number : 0;
        var key = fill >= 1 ? "Danger" : fill >= 0.8 ? "Warning" : "Primary";
        return Application.Current?.Resources.TryGetValue(key, out var colour) == true ? colour : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
