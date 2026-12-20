#if HAS_GENERATED_CLIENT
using System.Net.Http.Json;
using System.Text.Json;

namespace ApexPost.Client;

/// <summary>A signed-in session's token, as the API returns it.</summary>
/// <param name="AccessToken">The compact JWT to send as <c>Authorization: Bearer ...</c>.</param>
/// <param name="ExpiresAtUtc">When the token expires (UTC).</param>
public sealed record AuthToken(string AccessToken, DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Hand-written companion to the generated client (which survives regeneration because it is a separate file).
/// The two token endpoints are deliberately left out of the OpenAPI document (<c>ExcludeFromDescription</c>), so NSwag
/// cannot generate them. Failures are thrown as the same <see cref="ApiException"/> the generated client throws,
/// so callers handle one error type.
/// </summary>
public sealed class ApexPostAuthClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>POST /api/auth/token: email and password for an active administrator.</summary>
    public Task<AuthToken> SignInAsync(string email, string password, CancellationToken cancellationToken = default) =>
        PostAsync("api/auth/token", new { email, password }, cancellationToken);

    /// <summary>POST /dev/token: Development only. Issues a token for a role without a password.</summary>
    public Task<AuthToken> GetDevTokenAsync(string role, string courierId, CancellationToken cancellationToken = default) =>
        PostAsync("dev/token", new { courierId, role }, cancellationToken);

    private async Task<AuthToken> PostAsync(string path, object body, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(path, body, Json, cancellationToken).ConfigureAwait(false);
        var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new ApiException("The server returned an error.", (int)response.StatusCode, text, new Dictionary<string, IEnumerable<string>>(), null);
        }

        return JsonSerializer.Deserialize<AuthToken>(text, Json)
               ?? throw new ApiException("The server returned an empty token.", (int)response.StatusCode, text, new Dictionary<string, IEnumerable<string>>(), null);
    }
}
#endif
