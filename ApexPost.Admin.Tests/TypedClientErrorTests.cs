using System.Net;
using System.Text;
using ApexPost.Admin.Services;
using ApexPost.Client;

namespace ApexPost.Admin.Tests;

/// <summary>Regression: the API's ProblemDetails text must survive the typed client and reach the screen.</summary>
public sealed class TypedClientErrorTests
{
    private sealed class Stub(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/problem+json") });
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, """{"title":"Invalid","errors":{"WeightKg":["Too heavy."]}}""", "WeightKg: Too heavy.")]
    [InlineData(HttpStatusCode.Conflict, """{"title":"Conflict","detail":"Already exists."}""", "Already exists.")]
    public async Task ErrorBody_ReachesTheScreen(HttpStatusCode status, string body, string expected)
    {
        using var http = new HttpClient(new Stub(status, body)) { BaseAddress = new Uri("https://api.test/") };
        var client = AdminApi.CreateClient(http);

        var exception = await Assert.ThrowsAnyAsync<ApiException>(() => client.CreateShipmentAsync(new ShipmentForm().ToCreate()));
        var error = ApiError.From(exception);

        Assert.Contains(expected, error.FieldErrors.Append(error.Message));
    }
}
