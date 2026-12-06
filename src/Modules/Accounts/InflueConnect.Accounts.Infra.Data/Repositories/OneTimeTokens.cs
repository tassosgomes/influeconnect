using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class OneTimeTokens(AccountsDbContext dbContext) : IOneTimeTokens
{
    private DbSet<OneTimeToken> Tokens => dbContext.Set<OneTimeToken>();

    public Task<Guid?> FindAccountIdAsync(string purpose, string tokenHash, CancellationToken cancellationToken)
        => Tokens.Where(token => token.Purpose == purpose && token.Hash == tokenHash)
            .Select(token => (Guid?)token.AccountId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<OneTimeToken?> FindAsync(string purpose, string tokenHash, CancellationToken cancellationToken)
        => Tokens.SingleOrDefaultAsync(token => token.Purpose == purpose && token.Hash == tokenHash, cancellationToken);

    public async Task ReplaceAsync(OneTimeToken token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Tokens
            .Where(previous => previous.Purpose == token.Purpose && previous.AccountId == token.AccountId
                && previous.UsedAt == null && previous.ReplacedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(previous => previous.ReplacedAt, now), cancellationToken);

        Tokens.Add(token);
    }
}
