using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Domain.SeedWork;

public interface ICreatorsUnitOfWork : IUnitOfWork
{
    Task<IShowcaseTransaction> LockShowcaseAsync(Guid accountId, CancellationToken cancellationToken);

    Task<bool> TryCommitShowcaseCreationAsync(CancellationToken cancellationToken);
}
