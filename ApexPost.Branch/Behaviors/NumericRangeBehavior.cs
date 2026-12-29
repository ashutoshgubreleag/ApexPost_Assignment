using System.Globalization;

namespace ApexPost.Branch.Behaviors;

/// <summary>Marks an Entry while its number is outside Minimum to Maximum. It never blocks typing; the API still validates.</summary>
public sealed class NumericRangeBehavior : Behavior<Entry>
{
    public double Minimum { get; set; } = double.MinValue;

    public double Maximum { get; set; } = double.MaxValue;

    protected override void OnAttachedTo(Entry entry)
    {
        base.OnAttachedTo(entry);
        entry.TextChanged += OnTextChanged;
        Check(entry);
    }

    protected override void OnDetachingFrom(Entry entry)
    {
        entry.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(entry);
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e) => Check((Entry)sender!);

    private void Check(Entry entry)
    {
        var text = entry.Text ?? string.Empty;
        var valid = text.Length == 0 ||
            ((double.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var number) ||
              double.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out number)) &&
             number >= Minimum && number <= Maximum);

        if (valid) entry.ClearValue(Entry.TextColorProperty);
        else if (Application.Current!.Resources.TryGetValue("Danger", out var danger)) entry.TextColor = (Color)danger;
    }
}
