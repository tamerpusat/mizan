using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mizan.UseCases.Diagnostics;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Mizan.Hosting;

/// <summary>
/// Sends traces, measurements and logs to whatever understands OpenTelemetry. Where to is decided outside,
/// with the standard variable OTEL_EXPORTER_OTLP_ENDPOINT. Without it, nothing is collected.
/// </summary>
public static class TelemetryExport
{
    private const string Database = "Npgsql";

    public static IServiceCollection AddTelemetryExport(
        this IServiceCollection services, string name, IConfiguration configuration)
    {
        if (string.IsNullOrEmpty(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            return services;
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(name, serviceNamespace: "mizan"))
            .WithTracing(tracing => tracing
                // Not the files of the interface and not the health checks: there are many, and they say little.
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => context.Request.Path.StartsWithSegments("/api", StringComparison.Ordinal))
                .AddSource(Telemetry.Name, Database))
            .WithMetrics(metrics => metrics
                .AddMeter(
                    Telemetry.Name,
                    Database,
                    "Microsoft.AspNetCore.Hosting",
                    "Microsoft.AspNetCore.RateLimiting",
                    "Microsoft.AspNetCore.Server.Kestrel",
                    "System.Runtime")
                // Connects a slow measurement with the trace that shows why it was slow.
                .SetExemplarFilter(ExemplarFilterType.TraceBased))
            .WithLogging(logging => { }, options => options.IncludeScopes = true)
            .UseOtlpExporter();

        return services;
    }
}
