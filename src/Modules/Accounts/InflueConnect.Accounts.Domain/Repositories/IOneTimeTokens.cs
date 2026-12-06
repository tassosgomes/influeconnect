using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Domain.Repositories;

public interface IOneTimeTokens
{
    Task<Guid?> FindAccountIdAsync(string purpose, string tokenHash, CancellationToken cancellationToken);
    Task<OneTimeToken?> FindAsync(string purpose, string tokenHash, CancellationToken cancellationToken);
    Task ReplaceAsync(OneTimeToken token, DateTimeOffset now, CancellationToken cancellationToken);
}
