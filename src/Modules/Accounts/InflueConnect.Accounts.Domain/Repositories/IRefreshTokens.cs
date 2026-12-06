using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Domain.Repositories;

public interface IRefreshTokens
{
    Task<Guid?> FindAccountIdAsync(string hash, CancellationToken cancellationToken);
    Task<RefreshToken?> FindAsync(string hash, CancellationToken cancellationToken);
    void Add(RefreshToken token);
    Task RevokeAccountAsync(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken);
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken);
}
