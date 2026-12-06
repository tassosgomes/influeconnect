using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class OneTimeToken : Entity
{
    public const string EmailConfirmation = "email_confirmation";

    public Guid AccountId { get; private init; }
    public string Purpose { get; private init; } = null!;
    public string Hash { get; private init; } = null!;
    public DateTimeOffset ExpiresAt { get; private init; }
    public DateTimeOffset? UsedAt { get; private set; }
    public DateTimeOffset? ReplacedAt { get; private set; }

    private OneTimeToken()
    {
    }

    public static OneTimeToken IssueEmailConfirmation(Guid accountId, string hash, DateTimeOffset now)
        => new()
        {
            AccountId = accountId,
            Purpose = EmailConfirmation,
            Hash = hash,
            ExpiresAt = now.AddHours(48)
        };

    public bool TryConsume(DateTimeOffset now)
    {
        if (UsedAt is not null || ReplacedAt is not null || ExpiresAt <= now)
        {
            return false;
        }

        UsedAt = now;
        return true;
    }
}
