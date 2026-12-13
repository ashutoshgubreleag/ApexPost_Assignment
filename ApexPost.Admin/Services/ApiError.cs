using System.Text.Json;
using ApexPost.Client;

namespace ApexPost.Admin.Services;

/// <summary>A failed API call turned into something a member of staff can read.</summary>
public sealed record ApiError(int Status, string Title, string Message, IReadOnlyList<string> FieldErrors, string? TraceId)
{
    public static ApiError Unreachable { get; } =
        new(0, "API unreachable", "The ApexPost API did not answer. Check that it is running and try again.", [], null);

    public static ApiError From(ApiException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return From(exception.StatusCode, exception.Response);
    }

    /// <summary>Reads a ProblemDetails or ValidationProblemDetails body; copes with an empty or non-JSON one.</summary>
    public static ApiError From(int status, string? body)
    {
        var (title, fallback) = status switch
        {
            400 => ("Check the values", "The API rejected the request."),
            401 => ("Signed out", "Your session is not valid. Please sign in again."),
            403 => ("Not allowed", "Your account may not perform this action."),
            404 => ("Not found", "That record no longer exists."),
            409 => ("Conflict", "The change conflicts with the current data."),
            429 => ("Too many attempts", "Wait a minute, then try again."),
            _ => ("Something went wrong", "The API could not complete the request."),
        };

        string? detail = null;
        string? traceId = null;
        var fields = new List<string>();
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var json = JsonDocument.Parse(body);
                var root = json.RootElement;
                detail = Text(root, "detail");
                traceId = Text(root, "traceId");
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                {
                    foreach (var field in errors.EnumerateObject().Where(f => f.Value.ValueKind == JsonValueKind.Array))
                    {
                        fields.AddRange(field.Value.EnumerateArray().Select(message => $"{field.Name}: {message.GetString()}"));
                    }
                }
            }
            catch (JsonException)
            {
                // Not ProblemDetails (for example an HTML error from a proxy): never show the raw body.
            }
        }

        return new ApiError(status, title, detail ?? fallback, fields, traceId);
    }

    private static string? Text(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
