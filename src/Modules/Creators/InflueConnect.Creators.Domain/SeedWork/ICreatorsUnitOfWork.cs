using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Domain.SeedWork;

public interface ICreatorsUnitOfWork : IUnitOfWork
{
    Task<bool> TryCommitShowcaseCreationAsync(CancellationToken cancellationToken);
}
