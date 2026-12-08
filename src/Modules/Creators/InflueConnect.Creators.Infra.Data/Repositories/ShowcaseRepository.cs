using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Repositories;

public sealed class ShowcaseRepository(CreatorsDbContext dbContext) : IShowcaseRepository
{
    public void Add(Showcase showcase) => dbContext.Set<Showcase>().Add(showcase);

    public Task<Showcase?> FindByAccountIdAsync(Guid accountId, CancellationToken cancellationToken)
        => dbContext.Set<Showcase>().AsNoTracking().AsSingleQuery()
            .SingleOrDefaultAsync(showcase => showcase.AccountId == accountId, cancellationToken);

    public Task<Showcase?> FindForUpdateAsync(Guid accountId, CancellationToken cancellationToken)
        => dbContext.Set<Showcase>().AsSingleQuery()
            .SingleOrDefaultAsync(showcase => showcase.AccountId == accountId, cancellationToken);

    public void MarkProfileUpdated(Showcase showcase)
    {
        var entry = dbContext.Entry(showcase);
        // Each PUT replaces both fields even when one equals the value originally read.
        entry.Property(item => item.PublicName).IsModified = true;
        entry.Property(item => item.Bio).IsModified = true;
        entry.Property(item => item.UpdatedAt).IsModified = true;
    }
}
