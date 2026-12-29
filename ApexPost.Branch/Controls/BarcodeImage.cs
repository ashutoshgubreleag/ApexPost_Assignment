using ZXing;
using ZXing.Common;

namespace ApexPost.Branch.Controls;

/// <summary>
/// Draws a barcode from the library's encoder. The library's own generator view throws on Windows
/// (its bitmap renderer overflows its buffer), and the label has to print from the laptop.
/// </summary>
public sealed class BarcodeImage : GraphicsView, IDrawable
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(string), typeof(BarcodeImage), propertyChanged: Redraw);

    public static readonly BindableProperty FormatProperty = BindableProperty.Create(
        nameof(Format), typeof(BarcodeFormat), typeof(BarcodeImage), BarcodeFormat.QR_CODE, propertyChanged: Redraw);

    public BarcodeImage() => Drawable = this;

    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public BarcodeFormat Format
    {
        get => (BarcodeFormat)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) => ((BarcodeImage)bindable).Invalidate();

    public void Draw(ICanvas canvas, RectF area)
    {
        // Always black on white: scanners need the contrast whatever the theme.
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(area);
        if (string.IsNullOrEmpty(Value)) return;

        // Asking for no particular size gives one cell per module. A linear code comes back one row high.
        var hints = new Dictionary<EncodeHintType, object> { [EncodeHintType.MARGIN] = Format == BarcodeFormat.QR_CODE ? 2 : 10 };
        var matrix = new MultiFormatWriter().encode(Value, Format, 0, 0, hints);
        var linear = Format != BarcodeFormat.QR_CODE;

        // Whole units per module, so no bar comes out wider than its neighbour.
        var unit = MathF.Floor(linear ? area.Width / matrix.Width : Math.Min(area.Width / matrix.Width, area.Height / matrix.Height));
        if (unit < 1) return;
        var height = linear ? area.Height : unit;
        var left = area.X + MathF.Floor((area.Width - unit * matrix.Width) / 2);
        var top = linear ? area.Y : area.Y + MathF.Floor((area.Height - unit * matrix.Height) / 2);

        // One path for all the modules: filled one by one, neighbours show hairline seams on high-density screens.
        var modules = new PathF();
        for (var y = 0; y < matrix.Height; y++)
        {
            for (var x = 0; x < matrix.Width; x++)
            {
                if (matrix[x, y]) modules.AppendRectangle(left + x * unit, top + y * height, unit, height);
            }
        }

        canvas.FillColor = Colors.Black;
        canvas.FillPath(modules);
    }
}
