namespace InflueConnect.SharedKernel.SeedWork;

public interface IUnitOfWork
{
    /// <summary>Persists changes and outbox events in a single database transaction.</summary>
    Task CommitAsync(CancellationToken cancellationToken);
}
