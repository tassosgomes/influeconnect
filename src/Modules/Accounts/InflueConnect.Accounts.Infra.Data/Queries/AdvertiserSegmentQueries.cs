using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Queries;

public sealed class AdvertiserSegmentQueries(AccountsDbContext dbContext) : IAdvertiserSegmentQueries
{
    public async Task<IReadOnlyList<AdvertiserSegmentOption>> ListActiveAsync(CancellationToken cancellationToken)
        => await dbContext.Set<AdvertiserSegment>().Where(segment => segment.IsActive)
            .OrderBy(segment => segment.Name).ThenBy(segment => segment.Id)
            .Select(segment => new AdvertiserSegmentOption(segment.Id, segment.Name)).ToListAsync(cancellationToken);

    public Task<AdvertiserSegmentOption> FindAsync(string id, CancellationToken cancellationToken)
        => dbContext.Set<AdvertiserSegment>().Where(segment => segment.Id == id)
            .Select(segment => new AdvertiserSegmentOption(segment.Id, segment.Name)).SingleAsync(cancellationToken);

    public Task<AdvertiserSegmentOption?> FindActiveAsync(string id, CancellationToken cancellationToken)
        => dbContext.Set<AdvertiserSegment>().Where(segment => segment.IsActive && segment.Id == id)
            .Select(segment => new AdvertiserSegmentOption(segment.Id, segment.Name)).SingleOrDefaultAsync(cancellationToken);
}
