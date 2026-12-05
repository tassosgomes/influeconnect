namespace InflueConnect.SharedKernel.SeedWork;

public interface IGenericRepository<TAggregate>
    where TAggregate : AggregateRoot
{
    Task InsertAsync(TAggregate aggregate, CancellationToken cancellationToken);
    Task<TAggregate?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task UpdateAsync(TAggregate aggregate, CancellationToken cancellationToken);
    Task DeleteAsync(TAggregate aggregate, CancellationToken cancellationToken);
}
