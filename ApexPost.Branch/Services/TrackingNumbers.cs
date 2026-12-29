using System.Text.RegularExpressions;

namespace ApexPost.Branch.Services;

public static partial class TrackingNumbers
{
    public const string Prefix = "APX-";

    public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);

    [GeneratedRegex(@"^APX-[0-9]{8}\z")]
    private static partial Regex Pattern();
}
