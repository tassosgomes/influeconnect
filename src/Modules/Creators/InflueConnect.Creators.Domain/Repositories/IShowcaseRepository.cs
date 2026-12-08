using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Domain.Repositories;

public interface IShowcaseRepository
{
    void Add(Showcase showcase);

    Task<Showcase?> FindByAccountIdAsync(Guid accountId, CancellationToken cancellationToken);

    Task<Showcase?> FindForUpdateAsync(Guid accountId, CancellationToken cancellationToken);

    void MarkProfileUpdated(Showcase showcase);
}
