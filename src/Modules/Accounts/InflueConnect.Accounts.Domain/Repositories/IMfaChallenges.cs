using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Domain.Repositories;

public interface IMfaChallenges
{
    void Add(MfaChallenge challenge);
}
