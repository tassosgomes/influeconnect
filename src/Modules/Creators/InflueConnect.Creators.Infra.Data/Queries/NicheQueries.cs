using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Queries;

public sealed class NicheQueries(CreatorsDbContext dbContext) : INicheQueries
{
    private IOrderedQueryable<Niche> OrderedCatalog => dbContext.Set<Niche>().AsNoTracking()
        .OrderBy(niche => niche.DisplayOrder).ThenBy(niche => niche.Id);

    public async Task<IReadOnlyList<Niche>> ListActiveAsync(CancellationToken cancellationToken)
        => await OrderedCatalog.Where(niche => niche.IsActive).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Niche>> ListByIdsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
        => await OrderedCatalog.Where(niche => ids.Contains(niche.Id)).ToListAsync(cancellationToken);
}
