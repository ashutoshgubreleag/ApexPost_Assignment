using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Converters;

/// <summary>A location fix to "18.52040° N, 73.85670° E (±12 m)".</summary>
public sealed class CoordinatesToTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not GeoFix fix) return "No location";
        var text = string.Create(culture,
            $"{Math.Abs(fix.Latitude):0.00000}° {(fix.Latitude < 0 ? "S" : "N")}, {Math.Abs(fix.Longitude):0.00000}° {(fix.Longitude < 0 ? "W" : "E")}");
        return fix.AccuracyMetres is { } metres ? string.Create(culture, $"{text} (±{metres:0} m)") : text;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
