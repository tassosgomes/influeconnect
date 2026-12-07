using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Repositories;

public sealed class ShowcaseRepository(CreatorsDbContext dbContext) : IShowcaseRepository
{
    public void Add(Showcase showcase) => dbContext.Set<Showcase>().Add(showcase);

    public Task<Showcase?> FindByAccountIdAsync(Guid accountId, CancellationToken cancellationToken)
        => dbContext.Set<Showcase>().AsNoTracking()
            .SingleOrDefaultAsync(showcase => showcase.AccountId == accountId, cancellationToken);
}
