using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class MfaChallenges(AccountsDbContext dbContext) : IMfaChallenges
{
    public void Add(MfaChallenge challenge) => dbContext.Set<MfaChallenge>().Add(challenge);
}
