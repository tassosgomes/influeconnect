using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class MfaChallenge : Entity
{
    public Guid AccountId { get; private init; }
    public string Hash { get; private init; } = null!;
    public DateTimeOffset ExpiresAt { get; private init; }
    public int Attempts { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }

    private MfaChallenge()
    {
    }

    public static MfaChallenge Issue(Guid accountId, string hash, DateTimeOffset now)
        => new() { AccountId = accountId, Hash = hash, ExpiresAt = now.AddMinutes(5) };
}
