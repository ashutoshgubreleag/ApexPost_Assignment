using ApexPost.Branch.Services;

namespace ApexPost.Branch.Behaviors;

/// <summary>Upper-cases the text, lets through only what can still become APX- and 8 digits, and marks the field until it matches.</summary>
public sealed class TrackingNumberBehavior : Behavior<Entry>
{
    public static readonly BindableProperty IsValidProperty = BindableProperty.Create(
        nameof(IsValid), typeof(bool), typeof(TrackingNumberBehavior), false, BindingMode.OneWayToSource);

    private Entry? _entry;

    public bool IsValid
    {
        get => (bool)GetValue(IsValidProperty);
        set => SetValue(IsValidProperty, value);
    }

    protected override void OnAttachedTo(Entry entry)
    {
        base.OnAttachedTo(entry);
        _entry = entry;
        // A behavior does not inherit the page's BindingContext by itself.
        BindingContext = entry.BindingContext;
        entry.BindingContextChanged += OnBindingContextChanged;
        entry.TextChanged += OnTextChanged;
        Check(entry);
    }

    protected override void OnDetachingFrom(Entry entry)
    {
        entry.TextChanged -= OnTextChanged;
        entry.BindingContextChanged -= OnBindingContextChanged;
        BindingContext = null;
        _entry = null;
        base.OnDetachingFrom(entry);
    }

    private void OnBindingContextChanged(object? sender, EventArgs e)
    {
        BindingContext = _entry?.BindingContext;
        if (_entry is not null) Check(_entry);
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e) => Check((Entry)sender!);

    private void Check(Entry entry)
    {
        var text = Filter(entry.Text ?? string.Empty);
        if (text != (entry.Text ?? string.Empty))
        {
            entry.Text = text; // Raises TextChanged again, with text that passes unchanged.
            entry.CursorPosition = text.Length;
            return;
        }

        IsValid = TrackingNumbers.IsValid(text);
        // Nothing typed yet (empty, or just the prefix) is not marked.
        if (IsValid || text.Length <= TrackingNumbers.Prefix.Length) entry.ClearValue(Entry.TextColorProperty);
        else if (Application.Current!.Resources.TryGetValue("Danger", out var danger)) entry.TextColor = (Color)danger;
    }

    private static string Filter(string text)
    {
        var kept = new System.Text.StringBuilder(12);
        foreach (var character in text.ToUpperInvariant())
        {
            if (kept.Length == TrackingNumbers.Prefix.Length + 8) break;
            var fits = kept.Length < TrackingNumbers.Prefix.Length
                ? character == TrackingNumbers.Prefix[kept.Length]
                : char.IsAsciiDigit(character);
            if (fits) kept.Append(character);
        }

        return kept.ToString();
    }
}
