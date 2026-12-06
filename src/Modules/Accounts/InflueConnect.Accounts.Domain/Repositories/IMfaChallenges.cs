using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Domain.Repositories;

public interface IMfaChallenges
{
    void Add(MfaChallenge challenge);
    Task<Guid?> FindAccountIdAsync(string hash, CancellationToken cancellationToken);
    Task<MfaChallenge?> FindAsync(string hash, CancellationToken cancellationToken);
    Task InvalidateAccountAsync(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken);
}
