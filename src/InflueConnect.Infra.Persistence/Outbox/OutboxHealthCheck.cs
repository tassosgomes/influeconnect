using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace InflueConnect.Infra.Persistence.Outbox;

public sealed class OutboxHealthCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processors = scope.ServiceProvider.GetServices<IModuleOutboxProcessor>();

            var totalExhausted = 0;
            var totalStale = 0;

            foreach (var processor in processors)
            {
                var snapshot = await processor.GetHealthSnapshotAsync(cancellationToken);
                totalExhausted += snapshot.ExhaustedCount;
                totalStale += snapshot.StalePendingCount;
            }

            var data = new Dictionary<string, object>
            {
                ["exhausted_messages"] = totalExhausted,
                ["stale_pending_messages"] = totalStale
            };

            if (totalExhausted > 0 || totalStale > 0)
            {
                return new HealthCheckResult(
                    context.Registration.FailureStatus,
                    data: data);
            }

            return HealthCheckResult.Healthy(data: data);
        }
        catch (NpgsqlException)
        {
            return new HealthCheckResult(context.Registration.FailureStatus);
        }
        catch (InvalidOperationException)
        {
            return new HealthCheckResult(context.Registration.FailureStatus);
        }
        catch (TimeoutException)
        {
            return new HealthCheckResult(context.Registration.FailureStatus);
        }
    }
}
