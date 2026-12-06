using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class MfaChallenges(AccountsDbContext dbContext) : IMfaChallenges
{
    public void Add(MfaChallenge challenge) => dbContext.Set<MfaChallenge>().Add(challenge);

    public Task<Guid?> FindAccountIdAsync(string hash, CancellationToken cancellationToken)
        => dbContext.Set<MfaChallenge>().Where(challenge => challenge.Hash == hash)
            .Select(challenge => (Guid?)challenge.AccountId).SingleOrDefaultAsync(cancellationToken);

    public Task<MfaChallenge?> FindAsync(string hash, CancellationToken cancellationToken)
        => dbContext.Set<MfaChallenge>().SingleOrDefaultAsync(challenge => challenge.Hash == hash, cancellationToken);

    public Task InvalidateAccountAsync(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken)
        => dbContext.Set<MfaChallenge>()
            .Where(challenge => challenge.AccountId == accountId && challenge.UsedAt == null && challenge.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update.SetProperty(challenge => challenge.UsedAt, now), cancellationToken);
}
