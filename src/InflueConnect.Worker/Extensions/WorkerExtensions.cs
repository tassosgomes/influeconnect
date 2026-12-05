using InflueConnect.Worker.Outbox;

namespace InflueConnect.Worker.Extensions;

public static class WorkerExtensions
{
    public static IServiceCollection AddWorkerConfiguration(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddHostedService<OutboxDispatcherWorker>();
        services.AddHostedService<OutboxCleanupWorker>();

        return services;
    }
}
