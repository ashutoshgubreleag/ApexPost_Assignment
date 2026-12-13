using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ApexPost.Admin.Tests;

/// <summary>Admin pages require sign-in (B1) and carry security headers.</summary>
public sealed class ProtectedRouteTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();

    public void Dispose() => _factory.Dispose();

    private HttpClient Client() => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost"),
    });

    [Theory]
    [InlineData("/")]
    [InlineData("/shipments")]
    [InlineData("/shipments/new")]
    [InlineData("/shipments/APX-10000001")]
    [InlineData("/shipments/APX-10000001/edit")]
    public async Task AnonymousVisitor_IsSentToLogin(string path)
    {
        using var client = Client();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task LoginPage_SaysWhenTheSessionExpired_AndSetsHeaders()
    {
        using var client = Client();

        var response = await client.GetAsync("/login?reason=expired");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Your session expired", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Contains("default-src 'self'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
    }
}
