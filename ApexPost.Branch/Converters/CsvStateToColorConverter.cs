using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Converters;

/// <summary>The colour of a row's message: danger when invalid or refused, success when created.</summary>
public sealed class CsvStateToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value switch
        {
            CsvRowState.Invalid or CsvRowState.Failed => "Danger",
            CsvRowState.Created => "Success",
            _ => "Primary",
        };
        return Application.Current?.Resources.TryGetValue(key, out var colour) == true ? colour : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
