using System.Net;
using System.Text;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;
using ApexPost.Models.Domain;
using ApexPost.Services.Abstractions;
using ApexPost.Services.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ApexPost.Api.Tests;

/// <summary>Regression tests for the Week 6 security findings (headers, scan history authorization, admin sign-in).</summary>
public sealed class Week6SecurityTests : IDisposable
{
    private const string AdminEmail = "admin@apexpost.test";
    private const string ClerkEmail = "clerk@apexpost.test";
    private const string Password = "test-only-password";

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private HttpClient LoginClient(int permitLimit = 100) => _factory
        .WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["RateLimiting:LoginPermitLimit"] = $"{permitLimit}" }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAuthenticationService>();
                services.AddScoped<IAuthenticationService, FakeAuthentication>();
            });
        })
        .CreateClient();

    private static StringContent Credentials(string email, string password) =>
        new($$"""{"email":"{{email}}","password":"{{password}}"}""", Encoding.UTF8, "application/json");

    [Theory]
    [InlineData("X-Content-Type-Options", "nosniff")]
    [InlineData("X-Frame-Options", "DENY")]
    [InlineData("Referrer-Policy", "strict-origin-when-cross-origin")]
    public async Task ApiResponses_CarrySecurityHeaders_EvenWhenRefused(string header, string expected)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v2/shipments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(expected, Assert.Single(response.Headers.GetValues(header)));
    }

    [Fact]
    public async Task ApiResponses_CarryContentSecurityPolicy()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v2/shipments");

        Assert.Contains("default-src 'self'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Courier_ReadingScanHistory_Returns403()
    {
        using var courier = _factory.CreateClient().SignedIn(_factory, ApiRoles.Courier, "C-2002");

        var response = await courier.GetAsync("/api/v2/shipments/APX-10000001/scans");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminLogin_WithAdministratorCredentials_IssuesAnAdminToken()
    {
        using var client = LoginClient();

        var response = await client.PostAsync("/api/auth/token", Credentials(AdminEmail, Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("accessToken", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AdminEmail, "wrong", HttpStatusCode.Unauthorized)]
    [InlineData("nobody@apexpost.test", Password, HttpStatusCode.Unauthorized)]
    [InlineData(ClerkEmail, Password, HttpStatusCode.Forbidden)]
    [InlineData("", "", HttpStatusCode.BadRequest)]
    public async Task AdminLogin_RefusesEveryoneElse(string email, string password, HttpStatusCode expected)
    {
        using var client = LoginClient();

        var response = await client.PostAsync("/api/auth/token", Credentials(email, password));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task AdminLogin_IsRateLimited()
    {
        using var client = LoginClient(permitLimit: 2);

        await client.PostAsync("/api/auth/token", Credentials(AdminEmail, "guess-1"));
        await client.PostAsync("/api/auth/token", Credentials(AdminEmail, "guess-2"));
        var third = await client.PostAsync("/api/auth/token", Credentials(AdminEmail, "guess-3"));

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    private sealed class FakeAuthentication : IAuthenticationService
    {
        public Task<StaffDto?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken)
        {
            StaffRole? role = email switch
            {
                AdminEmail => StaffRole.Administrator,
                ClerkEmail => StaffRole.CounterClerk,
                _ => null,
            };
            return Task.FromResult(role is { } r && password == Password
                ? new StaffDto(1, "Test Person", email, r, default!, true)
                : null);
        }
    }
}
