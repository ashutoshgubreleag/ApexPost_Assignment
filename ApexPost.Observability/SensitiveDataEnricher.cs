using System.Text.RegularExpressions;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Observability;

/// <summary>
/// Last line of defence before any sink: masks values by property name (passwords, tokens, keys, personal data)
/// and by shape (JWTs, bearer headers, connection-string passwords, email addresses), including inside
/// destructured objects such as <c>{@Request}</c>.
/// </summary>
public sealed partial class SensitiveDataEnricher : ILogEventEnricher
{
    public const string Mask = "***";

    private static readonly string[] SensitiveNames =
    [
        "password", "token", "apikey", "api_key", "authorization", "secret", "signingkey", "connectionstring",
        "cookie", "email", "phone", "recipient", "address", "signature",
    ];

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        foreach (var property in logEvent.Properties.ToList())
        {
            var masked = Scrub(property.Key, property.Value);
            if (!ReferenceEquals(masked, property.Value))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(property.Key, masked));
            }
        }
    }

    private static bool IsSensitive(string name) =>
        SensitiveNames.Any(sensitive => name.Contains(sensitive, StringComparison.OrdinalIgnoreCase));

    // Kestrel logs "Now listening on: {address}": a server URL, not a postal address.
    private static bool IsListeningUrl(string name, LogEventPropertyValue value) =>
        name == "address" && value is ScalarValue { Value: string text } && text.StartsWith("http", StringComparison.OrdinalIgnoreCase);

    private static LogEventPropertyValue Scrub(string name, LogEventPropertyValue value)
    {
        if (IsSensitive(name) && !IsListeningUrl(name, value))
        {
            return new ScalarValue(Mask);
        }

        return value switch
        {
            ScalarValue { Value: string text } => ScrubText(text) is var clean && clean == text ? value : new ScalarValue(clean),
            StructureValue structure => new StructureValue(
                structure.Properties.Select(p => new LogEventProperty(p.Name, Scrub(p.Name, p.Value))), structure.TypeTag),
            SequenceValue sequence => new SequenceValue(sequence.Elements.Select(e => Scrub(name, e))),
            DictionaryValue dictionary => new DictionaryValue(dictionary.Elements.Select(e =>
                KeyValuePair.Create(e.Key, Scrub(e.Key.Value?.ToString() ?? name, e.Value)))),
            _ => value,
        };
    }

    public static string ScrubText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var clean = Jwt().Replace(text, Mask);
        clean = Bearer().Replace(clean, "Bearer " + Mask);
        clean = ConnectionSecret().Replace(clean, "$1=" + Mask);
        return Email().Replace(clean, Mask);
    }

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]*", RegexOptions.None, 250)]
    private static partial Regex Jwt();

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9._~+/=-]+", RegexOptions.IgnoreCase, 250)]
    private static partial Regex Bearer();

    [GeneratedRegex(@"\b(Password|Pwd)\s*=\s*[^;""\s]+", RegexOptions.IgnoreCase, 250)]
    private static partial Regex ConnectionSecret();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.None, 250)]
    private static partial Regex Email();
}
