using System.Text.Json;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace InflueConnect.Api.Extensions;

public static class HealthChecksExtensions
{
    public const string LiveTag = "live";
    public const string ReadyTag = "ready";

    private static readonly TimeSpan PostgresTimeout = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddHealthChecksConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(ModulePersistenceExtensions.DefaultConnectionStringName);

        var healthChecks = services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: [LiveTag])
            .AddCheck<OutboxHealthCheck>(
                "outbox",
                failureStatus: HealthStatus.Degraded,
                tags: [ReadyTag]);

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            healthChecks.AddNpgSql(
                connectionString,
                name: "postgresql",
                failureStatus: HealthStatus.Unhealthy,
                tags: [ReadyTag],
                timeout: PostgresTimeout);
        }
        else
        {
            healthChecks.AddCheck(
                "postgresql",
                () => HealthCheckResult.Unhealthy(),
                tags: [ReadyTag]);
        }

        return services;
    }

    public static IEndpointRouteBuilder MapHealthChecksEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(LiveTag),
            ResponseWriter = WriteStatusOnlyResponseAsync
        });

        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(ReadyTag),
            ResponseWriter = WriteStatusOnlyResponseAsync
        });

        return endpoints;
    }

    private static Task WriteStatusOnlyResponseAsync(HttpContext context, HealthReport report)
    {
        // Public health responses expose only status: no descriptions, hosts, exceptions or PII.
        context.Response.ContentType = "application/json; charset=utf-8";
        var payload = JsonSerializer.Serialize(new { status = report.Status.ToString() });
        return context.Response.WriteAsync(payload, context.RequestAborted);
    }
}
