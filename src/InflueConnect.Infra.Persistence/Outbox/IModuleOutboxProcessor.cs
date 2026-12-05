namespace InflueConnect.Infra.Persistence.Outbox;

public interface IModuleOutboxProcessor
{
    string ModuleName { get; }

    Task<int> ProcessBatchAsync(CancellationToken cancellationToken);
    Task<int> CleanupProcessedAsync(CancellationToken cancellationToken);
    Task<OutboxHealthSnapshot> GetHealthSnapshotAsync(CancellationToken cancellationToken);
}
