using ApexPost.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace ApexPost.Admin.Services;

/// <summary>
/// The one way pages call the API: the Week 4 typed client, carrying the signed-in administrator's JWT.
/// A 401 ends the session; every other failure comes back as an <see cref="ApiError"/> to show.
/// (A DelegatingHandler cannot be used for the token: HttpClientFactory builds handlers outside the Blazor circuit's scope.)
/// </summary>
public sealed class AdminApi(IHttpClientFactory clients, AuthenticationStateProvider authentication, NavigationManager navigation)
{
    public const string HttpClientName = "apexpost-api";

    public async Task<(T? Value, ApiError? Error)> CallAsync<T>(Func<IApexPostClient, Task<T>> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        var state = await authentication.GetAuthenticationStateAsync();
        using var http = clients.CreateClient(HttpClientName);
        var token = state.User.FindFirst(AdminSession.TokenClaim)?.Value;
        if (token is not null)
        {
            http.DefaultRequestHeaders.Authorization = new("Bearer", token);
        }

        try
        {
            return (await call(CreateClient(http)), null);
        }
        catch (ApiException exception) when (exception.StatusCode == StatusCodes.Status401Unauthorized)
        {
            navigation.NavigateTo("/session-expired", forceLoad: true);
            return (default, ApiError.From(exception));
        }
        catch (ApiException exception)
        {
            return (default, ApiError.From(exception));
        }
        catch (HttpRequestException)
        {
            return (default, ApiError.Unreachable);
        }
    }

    /// <summary>
    /// The typed client, keeping each error body as text: without this it deserialises from the stream and
    /// <see cref="ApiException.Response"/> is empty, so the API's messages would be lost.
    /// </summary>
    internal static IApexPostClient CreateClient(HttpClient http) => new ApexPostClient(http) { ReadResponseAsString = true };

    /// <summary>For calls without a response body (delete).</summary>
    public async Task<ApiError?> SendAsync(Func<IApexPostClient, Task> call)
    {
        var (_, error) = await CallAsync(async client =>
        {
            await call(client);
            return true;
        });
        return error;
    }
}
