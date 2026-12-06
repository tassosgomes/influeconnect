using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class RefreshTokens(AccountsDbContext dbContext) : IRefreshTokens
{
    private DbSet<RefreshToken> Tokens => dbContext.Set<RefreshToken>();

    public Task<Guid?> FindAccountIdAsync(string hash, CancellationToken cancellationToken)
        => Tokens.Where(token => token.Hash == hash).Select(token => (Guid?)token.AccountId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<RefreshToken?> FindAsync(string hash, CancellationToken cancellationToken)
        => Tokens.SingleOrDefaultAsync(token => token.Hash == hash, cancellationToken);

    public void Add(RefreshToken token) => Tokens.Add(token);

    public async Task RevokeAccountAsync(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Tokens.Where(token => token.AccountId == accountId && token.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAt, now), cancellationToken);
    }

    public async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Tokens.Where(token => token.FamilyId == familyId && token.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAt, now), cancellationToken);
    }
}
