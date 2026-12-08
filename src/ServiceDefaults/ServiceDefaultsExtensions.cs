using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace MiniTube.ServiceDefaults;

/// <summary>
/// What every MiniTube service gets: JSON console logs, OpenTelemetry (logs, traces, metrics)
/// and a /health endpoint. Call <see cref="AddServiceDefaults"/> on the builder and
/// <see cref="MapDefaultEndpoints"/> on the app.
/// </summary>
public static class ServiceDefaultsExtensions
{
    private const string HealthPath = "/health";

    public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder builder)
    {
        builder.Logging.AddJsonConsole();

        // The OpenTelemetry SDK reads the standard OTEL_* environment variables itself:
        // OTEL_SERVICE_NAME names the service in the dashboard, OTEL_EXPORTER_OTLP_ENDPOINT says where to send.
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var openTelemetry = builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddMeter("System.Runtime")) // ponytail: .NET 9+ publishes GC/thread-pool metrics itself, no package needed
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !context.Request.Path.StartsWithSegments(HealthPath))
                .AddHttpClientInstrumentation()
                .AddSource("Azure.*")); // Azure SDK spans (Blob storage); nothing in services that don't use it

        // The Azure SDK only emits those spans when this switch is on.
        AppContext.SetSwitch("Azure.Experimental.EnableActivitySource", true);

        // Export only when an endpoint is configured, so a bare `dotnet run` doesn't try to reach a dashboard.
        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            openTelemetry.UseOtlpExporter();
        }

        // Liveness only for now: "the process is up". Each service adds checks for its own
        // dependencies (Postgres, RabbitMQ…) in the phase where it starts using them.
        builder.Services.AddHealthChecks();

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        app.MapHealthChecks(HealthPath);
        return app;
    }
}
