using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class EmailConfirmationTokens(AccountsDbContext dbContext) : IEmailConfirmationTokens
{
    private IQueryable<OneTimeToken> Confirmations => dbContext.Set<OneTimeToken>()
        .Where(token => token.Purpose == OneTimeToken.EmailConfirmation);

    public Task<Guid?> FindAccountIdAsync(string tokenHash, CancellationToken cancellationToken)
        => Confirmations.Where(token => token.Hash == tokenHash)
            .Select(token => (Guid?)token.AccountId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<OneTimeToken> GetAsync(string tokenHash, CancellationToken cancellationToken)
        => Confirmations.SingleAsync(token => token.Hash == tokenHash, cancellationToken);

    public async Task ReplaceAsync(OneTimeToken token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Confirmations
            .Where(previous => previous.AccountId == token.AccountId && previous.UsedAt == null && previous.ReplacedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(previous => previous.ReplacedAt, now), cancellationToken);

        dbContext.Set<OneTimeToken>().Add(token);
    }
}
