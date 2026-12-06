using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class TermsVersions(AccountsDbContext dbContext) : ITermsVersions
{
    public Task<TermsVersion> GetCurrentAsync(CancellationToken cancellationToken)
        => dbContext.Set<TermsVersion>().AsNoTracking().SingleAsync(terms => terms.IsCurrent, cancellationToken);
}
