using System.Reflection;
using System.Text.Json;
using InflueConnect.Infra.Observability.Options;
using InflueConnect.Infra.Observability.Privacy;
using InflueConnect.SharedKernel.Observability;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Sentry;

namespace InflueConnect.Infra.Observability.Extensions;

public static class ObservabilityExtensions
{
    private static readonly TimeSpan DefaultShutdownTimeout = TimeSpan.FromSeconds(30);
    private static readonly HashSet<string> SensitiveRequestHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "Cookie",
        "Referer",
        "X-Forwarded-For",
        "X-Real-IP",
        "CF-Connecting-IP",
        "CF-Connecting-IPv6",
        "True-Client-IP",
        "X-Client-IP",
        "Forwarded",
        "X-Original-For"
    };

    public static WebApplicationBuilder AddObservabilityConfiguration(
        this WebApplicationBuilder builder,
        Assembly hostAssembly)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(hostAssembly);

        var otelOptions = builder.Configuration
            .GetSection(OpenTelemetryOptions.SectionName)
            .Get<OpenTelemetryOptions>();

        if (string.IsNullOrWhiteSpace(otelOptions?.ServiceName))
        {
            throw new InvalidOperationException(
                $"Required configuration '{OpenTelemetryOptions.SectionName}:{nameof(OpenTelemetryOptions.ServiceName)}' is missing.");
        }

        builder.Services.AddOptions<OpenTelemetryOptions>()
            .Bind(builder.Configuration.GetSection(OpenTelemetryOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ServiceName), "OpenTelemetry:ServiceName is required.")
            .ValidateOnStart();

        builder.Services.Configure<HostOptions>(options =>
        {
            options.ShutdownTimeout = DefaultShutdownTimeout;
        });

        ConfigureStructuredLogging(builder);
        ConfigureOpenTelemetry(builder, otelOptions.ServiceName, hostAssembly);
        ConfigureSentry(builder);

        return builder;
    }

    private static void ConfigureStructuredLogging(WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
        builder.Logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.TimestampFormat = "O";
            options.UseUtcTimestamp = true;
            options.JsonWriterOptions = new JsonWriterOptions { Indented = false };
        });
    }

    private static void ConfigureOpenTelemetry(
        WebApplicationBuilder builder,
        string serviceName,
        Assembly hostAssembly)
    {
        var serviceVersion = hostAssembly.GetName().Version?.ToString() ?? "0.0.0";
        var environmentName = builder.Environment.EnvironmentName;

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeScopes = true;
            logging.IncludeFormattedMessage = true;
        });

        var otelBuilder = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName: serviceName, serviceVersion: serviceVersion)
                .AddAttributes(
                [
                    new KeyValuePair<string, object>("deployment.environment.name", environmentName)
                ]))
            .WithTracing(tracing => tracing
                .AddSource(InflueConnectTelemetry.SourceName)
                .AddAspNetCoreInstrumentation(options =>
                {
                    options.Filter = httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase);
                })
                .AddHttpClientInstrumentation()
                .AddEntityFrameworkCoreInstrumentation()
                .AddNpgsql()
                .AddProcessor(new SensitiveQueryProcessor()))
            .WithMetrics(metrics => metrics
                .AddMeter(InflueConnectTelemetry.SourceName)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation());

        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            otelBuilder.UseOtlpExporter();
        }
    }

    private static void ConfigureSentry(WebApplicationBuilder builder)
    {
        var sentrySettings = builder.Configuration
            .GetSection(SentrySettings.SectionName)
            .Get<SentrySettings>();

        var dsn = sentrySettings?.Dsn;
        if (string.IsNullOrWhiteSpace(dsn))
        {
            dsn = builder.Configuration["SENTRY_DSN"];
        }

        if (string.IsNullOrWhiteSpace(dsn))
        {
            return;
        }

        var sampleRate = sentrySettings?.TracesSampleRate ?? 0.1;

        builder.WebHost.UseSentry(options =>
        {
            options.Dsn = dsn;
            options.Environment = builder.Environment.EnvironmentName;
            options.SendDefaultPii = false;
            options.TracesSampleRate = sampleRate;
            options.SetBeforeSend((sentryEvent, _) =>
            {
                sentryEvent.User = new SentryUser();
                ScrubRequest(sentryEvent.Request);
                return sentryEvent;
            });
            options.SetBeforeSendTransaction(transaction =>
            {
                transaction.User = new SentryUser();
                ScrubRequest(transaction.Request);
                return transaction;
            });
        });
    }

    private static void ScrubRequest(SentryRequest? request)
    {
        if (request is null)
        {
            return;
        }

        request.Url = SensitiveQuery.ScrubUrl(request.Url);
        if (SensitiveQuery.ContainsSensitiveValue(request.QueryString))
        {
            request.QueryString = null;
        }

        request.Cookies = null;
        request.Data = null;
        var headersToRemove = request.Headers.Keys.Where(SensitiveRequestHeaders.Contains).ToArray();
        foreach (var header in headersToRemove)
        {
            request.Headers.Remove(header);
        }
    }
}
