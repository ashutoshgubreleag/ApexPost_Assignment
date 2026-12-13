using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

namespace ApexPost.Observability;

/// <summary>Serilog and OpenTelemetry wiring. Levels and sinks come from the <c>Serilog</c> configuration section.</summary>
public static class ObservabilityExtensions
{
    /// <summary>Set this (for example <c>http://localhost:4317</c>) to export traces, metrics and logs over OTLP.</summary>
    public const string OtlpEndpointKey = "Telemetry:OtlpEndpoint";

    public static WebApplicationBuilder AddApexPostObservability(this WebApplicationBuilder builder, string serviceName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        builder.Services.AddSerilog(
            (services, logger) =>
            {
                var configuration = services.GetRequiredService<IConfiguration>();
                logger.ReadFrom.Configuration(configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext()
                    .Enrich.WithMachineName()
                    .Enrich.WithEnvironmentName()
                    .Enrich.WithProperty("Application", serviceName)
                    .Enrich.With<SensitiveDataEnricher>(); // last, so it also sees what the others added

                if (configuration[OtlpEndpointKey] is { Length: > 0 } endpoint)
                {
                    logger.WriteTo.OpenTelemetry(options =>
                    {
                        options.Endpoint = endpoint;
                        options.ResourceAttributes = new Dictionary<string, object> { ["service.name"] = serviceName };
                    });
                }
            },
            preserveStaticLogger: false, // request logging writes through the static logger
            writeToProviders: true);
        builder.Logging.ClearProviders(); // Serilog's sinks replace the default console provider

        if (builder.Configuration[OtlpEndpointKey] is { Length: > 0 } otlp)
        {
            var uri = new Uri(otlp);
            builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(serviceName))
                .WithTracing(tracing => tracing
                    .AddSource(ApexPostTelemetry.SourceName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddSqlClientInstrumentation()
                    .AddOtlpExporter(o => o.Endpoint = uri))
                .WithMetrics(metrics => metrics
                    .AddMeter(ApexPostTelemetry.SourceName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter(o => o.Endpoint = uri));
        }

        return builder;
    }

    /// <summary>One summary line per request. Headers, bodies and query strings are never added.</summary>
    public static IApplicationBuilder UseApexPostRequestLogging(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = (diagnostics, http) =>
        {
            var userId = http.User.FindFirstValue("courierId") ?? http.User.FindFirstValue("sub");
            if (userId is not null)
            {
                diagnostics.Set("UserId", userId); // an opaque id, never a name or email
            }
        });
}
