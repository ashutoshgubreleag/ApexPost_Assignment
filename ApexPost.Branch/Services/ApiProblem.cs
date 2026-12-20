namespace ApexPost.Branch.Services;

/// <summary>
/// A failed call, in the app's own type: no NSwag or HTTP type ever reaches a ViewModel or page.
/// Status 0 means the server could not be reached.
/// </summary>
public sealed class ApiProblem(int status, string title, string? detail = null, IReadOnlyDictionary<string, string[]>? fieldErrors = null)
    : Exception(detail ?? title)
{
    public int Status { get; } = status;
    public string Title { get; } = title;
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; } = fieldErrors ?? new Dictionary<string, string[]>();
    public bool IsNetwork => Status == 0;

    public static ApiProblem Unreachable() => new(0, "Can't reach the server", "Can't reach the server. Check your connection and try again.");
}

/// <summary>Turns an <see cref="ApiProblem"/> into the sentence the user reads. One place, so every screen says the same thing.</summary>
public static class ApiErrorMapper
{
    public static string Describe(ApiProblem problem) => problem.Status switch
    {
        0 => "Can't reach the server. Check your connection and try again.",
        400 => "Please correct the highlighted fields.",
        401 => "Session expired. Please sign in again.",
        403 => "You don't have permission to do that.",
        404 => "Shipment not found.",
        409 => string.IsNullOrWhiteSpace(problem.Message) ? "That change conflicts with the current data." : problem.Message,
        429 => "Too many attempts. Wait a minute and try again.",
        _ => "Something went wrong on the server. Please try again.",
    };
}
