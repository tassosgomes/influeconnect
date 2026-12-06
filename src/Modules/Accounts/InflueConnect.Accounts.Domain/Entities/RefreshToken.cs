using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class RefreshToken : Entity
{
    public Guid AccountId { get; private init; }
    public Guid FamilyId { get; private init; }
    public string Hash { get; private init; } = null!;
    public DateTimeOffset ExpiresAt { get; private init; }
    public DateTimeOffset? UsedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    private RefreshToken()
    {
    }

    public static RefreshToken Issue(Guid accountId, string hash, DateTimeOffset now)
        => Create(accountId, Guid.CreateVersion7(now), hash, now);

    public RefreshToken? TryRotate(string replacementHash, DateTimeOffset now)
    {
        if (UsedAt is not null || RevokedAt is not null || ExpiresAt <= now)
        {
            return null;
        }

        UsedAt = now;
        return Create(AccountId, FamilyId, replacementHash, now);
    }

    private static RefreshToken Create(Guid accountId, Guid familyId, string hash, DateTimeOffset now)
        => new() { AccountId = accountId, FamilyId = familyId, Hash = hash, ExpiresAt = now.AddDays(30) };
}
