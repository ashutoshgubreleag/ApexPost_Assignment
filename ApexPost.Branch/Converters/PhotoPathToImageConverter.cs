using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>A photo's full path to an image, or the placeholder when there is no photo or the file is gone.</summary>
public sealed class PhotoPathToImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string path && File.Exists(path) ? ImageSource.FromFile(path) : ImageSource.FromFile("photo_placeholder.png");

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
