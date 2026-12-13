using System.Globalization;
using System.Threading.RateLimiting;
using ApexPost.Models.Domain;
using ApexPost.Services.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ApexPost.Api.Security;

/// <summary>Body of <c>POST /api/auth/token</c>.</summary>
internal sealed record AdminLoginRequest(string? Email, string? Password);

/// <summary>
/// Credential sign-in for back-office staff. Unlike <c>/dev/token</c> it exists in every environment, checks the
/// password against the staff table, issues a token only to an active Administrator, and is rate limited per address.
/// </summary>
internal static partial class AdminLoginEndpoint
{
    public const string Route = "/api/auth/token";
    public const string RateLimitPolicy = "login";

    /// <summary>Registers the per-address fixed window that slows password guessing.</summary>
    public static IServiceCollection AddLoginRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicy, http =>
            {
                var config = http.RequestServices.GetRequiredService<IConfiguration>();
                return RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = config.GetValue("RateLimiting:LoginPermitLimit", 5),
                        Window = TimeSpan.FromSeconds(config.GetValue("RateLimiting:LoginWindowSeconds", 60)),
                        QueueLimit = 0,
                    });
            });
        });
        return services;
    }

    public static IEndpointRouteBuilder MapAdminLogin(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapPost(Route, HandleAsync)
            .AllowAnonymous()
            .ExcludeFromDescription()
            .RequireRateLimiting(RateLimitPolicy)
            .WithName("IssueAdminToken");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        AdminLoginRequest? request,
        IAuthenticationService authentication,
        ITokenService tokens,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(request?.Email))
        {
            errors["email"] = ["Email is required."];
        }

        if (string.IsNullOrEmpty(request?.Password))
        {
            errors["password"] = ["Password is required."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors, title: "Invalid sign-in request");
        }

        var logger = loggers.CreateLogger(typeof(AdminLoginEndpoint));
        var staff = await authentication.AuthenticateAsync(request!.Email!, request.Password!, cancellationToken).ConfigureAwait(false);
        if (staff is null)
        {
            // The email is personal data and the password is a secret: neither is logged.
            LogFailed(logger);
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized", detail: "The email or password is incorrect.");
        }

        if (staff.Role != StaffRole.Administrator)
        {
            LogNotAdministrator(logger, staff.Id);
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: "Only administrators may use the admin panel.");
        }

        var issued = tokens.Issue($"staff-{staff.Id.ToString(CultureInfo.InvariantCulture)}", ApiRoles.Admin);
        LogSignedIn(logger, staff.Id);
        return Results.Ok(new DevTokenResponse(issued.AccessToken, issued.ExpiresAtUtc));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Admin sign-in failed")]
    private static partial void LogFailed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Staff {StaffId} is not an administrator; admin sign-in refused")]
    private static partial void LogNotAdministrator(ILogger logger, int staffId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Administrator {StaffId} signed in")]
    private static partial void LogSignedIn(ILogger logger, int staffId);
}
