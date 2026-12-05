using System.Diagnostics.CodeAnalysis;
using InflueConnect.Infra.Persistence.Outbox;

namespace InflueConnect.Worker.Outbox;

public sealed class OutboxCleanupWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CleanupInterval);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunCleanupAsync(stoppingToken);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A single cleanup failure must be logged and must not terminate the background worker.")]
    private async Task RunCleanupAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processors = scope.ServiceProvider.GetServices<IModuleOutboxProcessor>();

            var totalDeleted = 0;
            foreach (var processor in processors)
            {
                stoppingToken.ThrowIfCancellationRequested();
                totalDeleted += await processor.CleanupProcessedAsync(stoppingToken);
            }

            if (totalDeleted > 0)
            {
                logger.LogInformation("Outbox cleanup removed {DeletedCount} processed messages", totalDeleted);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal graceful shutdown.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Outbox cleanup cycle failed");
        }
    }
}
