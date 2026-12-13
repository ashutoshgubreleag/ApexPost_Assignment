using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ApexPost.Admin.Services;

/// <summary>
/// Sign-in against the API and the local session. The JWT stays server side inside the encrypted, HttpOnly
/// authentication cookie, which expires at the same moment as the token.
/// </summary>
public sealed class AdminSession(IHttpClientFactory clients)
{
    public const string TokenClaim = "apexpost:access_token";
    public const string AdminRole = "Admin";

    private sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAtUtc);

    public async Task<ApiError?> SignInAsync(HttpContext http, string email, string password)
    {
        ArgumentNullException.ThrowIfNull(http);
        using var client = clients.CreateClient(AdminApi.HttpClientName);
        try
        {
            using var response = await client.PostAsJsonAsync("api/auth/token", new { email, password }, http.RequestAborted);
            if (!response.IsSuccessStatusCode)
            {
                return ApiError.From((int)response.StatusCode, await response.Content.ReadAsStringAsync(http.RequestAborted));
            }

            var token = (await response.Content.ReadFromJsonAsync<TokenResponse>(http.RequestAborted))!;
            var identity = new ClaimsIdentity(
                [new(ClaimTypes.Name, email), new(ClaimTypes.Role, AdminRole), new(TokenClaim, token.AccessToken)],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { ExpiresUtc = token.ExpiresAtUtc, AllowRefresh = false });
            return null;
        }
        catch (HttpRequestException)
        {
            return ApiError.Unreachable;
        }
    }
}
