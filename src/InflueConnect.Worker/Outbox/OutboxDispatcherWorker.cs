using System.Diagnostics.CodeAnalysis;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.Extensions.Options;

namespace InflueConnect.Worker.Outbox;

public sealed class OutboxDispatcherWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxOptions> options,
    ILogger<OutboxDispatcherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(options.Value.PollingIntervalSeconds);
        using var timer = new PeriodicTimer(interval);

        logger.LogInformation("Outbox dispatcher started with polling interval {IntervalSeconds}s", interval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunCycleAsync(stoppingToken);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A single polling cycle failure must be logged and must not terminate the background worker.")]
    private async Task RunCycleAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processors = scope.ServiceProvider.GetServices<IModuleOutboxProcessor>();

            foreach (var processor in processors)
            {
                stoppingToken.ThrowIfCancellationRequested();
                await processor.ProcessBatchAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal graceful shutdown.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Outbox dispatcher polling cycle failed");
        }
    }
}
