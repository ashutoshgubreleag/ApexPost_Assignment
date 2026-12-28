using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>A distance in metres as "850 m" or "2.4 km". Empty when there is no distance.</summary>
public sealed class MetresToTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double metres) return string.Empty;
        // Rounded to tens first, so 999 m reads "1.0 km" and never "1000 m".
        var rounded = Math.Round(metres / 10) * 10;
        return rounded < 1000 ? string.Format(culture, "{0:0} m", rounded) : string.Format(culture, "{0:#,0.0} km", metres / 1000);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
