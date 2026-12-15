using ApexPost.Admin.Components;
using ApexPost.Admin.Services;
using ApexPost.Observability;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.AddApexPostObservability("apexpost-admin");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.Name = "__Host-ApexPost.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.SlidingExpiration = false;
    });
// The antiforgery cookie is not Secure by default; the panel is HTTPS only.
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddHttpClient(AdminApi.HttpClientName, (services, http) =>
    http.BaseAddress = new Uri(services.GetRequiredService<IConfiguration>()["Api:BaseAddress"]
        ?? throw new InvalidOperationException("Api:BaseAddress is not configured.")));
builder.Services.AddScoped<AdminApi>();
builder.Services.AddScoped<AdminSession>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; " +
        "form-action 'self'; frame-ancestors 'none'; base-uri 'self'; object-src 'none'";
    headers.XContentTypeOptions = "nosniff";
    headers.XFrameOptions = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    return next(context);
});
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseApexPostRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
// Blazor would append a second frame-ancestors header; the policy above already has it.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode(options => options.ContentSecurityFrameAncestorsPolicy = null);

// Sign-out changes state, so it is a POST protected by the antiforgery token.
app.MapPost("/logout", async (HttpContext http, IAntiforgery antiforgery) =>
{
    await antiforgery.ValidateRequestAsync(http);
    await http.SignOutAsync();
    return Results.LocalRedirect("/login");
});
// Used when the API answers 401: the token is already useless, so dropping the cookie is safe from a GET.
app.MapGet("/session-expired", async (HttpContext http) =>
{
    await http.SignOutAsync();
    return Results.LocalRedirect("/login?reason=expired");
});

await app.RunAsync();

/// <summary>Entry point type, public so tests can host the app.</summary>
public partial class Program;
