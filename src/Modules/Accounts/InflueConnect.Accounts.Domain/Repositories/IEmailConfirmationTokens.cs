using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Domain.Repositories;

public interface IEmailConfirmationTokens
{
    Task<Guid?> FindAccountIdAsync(string tokenHash, CancellationToken cancellationToken);
    Task<OneTimeToken> GetAsync(string tokenHash, CancellationToken cancellationToken);
    Task ReplaceAsync(OneTimeToken token, DateTimeOffset now, CancellationToken cancellationToken);
}
