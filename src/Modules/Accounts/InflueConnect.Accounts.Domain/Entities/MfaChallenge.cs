using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class MfaChallenge : Entity
{
    private const int MaximumAttempts = 5;

    public Guid AccountId { get; private init; }
    public string Hash { get; private init; } = null!;
    public DateTimeOffset ExpiresAt { get; private init; }
    public int Attempts { get; private set; }
    public bool EnrollmentStarted { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }

    private MfaChallenge()
    {
    }

    public static MfaChallenge Issue(Guid accountId, string hash, DateTimeOffset now)
        => new() { AccountId = accountId, Hash = hash, ExpiresAt = now.AddMinutes(5) };

    public bool IsUsable(DateTimeOffset now) => UsedAt is null && ExpiresAt > now && Attempts < MaximumAttempts;

    public void StartEnrollment() => EnrollmentStarted = true;

    public void RecordFailure() => Attempts++;

    public void Consume(DateTimeOffset now) => UsedAt = now;
}
