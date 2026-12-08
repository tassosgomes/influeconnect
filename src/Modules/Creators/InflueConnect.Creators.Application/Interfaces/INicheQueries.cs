using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Application.Interfaces;

public interface INicheQueries
{
    Task<IReadOnlyList<Niche>> ListActiveAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Niche>> ListByIdsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken);
}
