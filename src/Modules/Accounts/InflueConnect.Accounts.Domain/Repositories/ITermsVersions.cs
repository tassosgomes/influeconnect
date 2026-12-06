using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Domain.Repositories;

public interface ITermsVersions
{
    Task<TermsVersion> GetCurrentAsync(CancellationToken cancellationToken);
}
