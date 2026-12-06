using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class AdminAction : Entity
{
    public const int ReasonMinimumLength = 5;
    public const int ReasonMaximumLength = 500;

    public string Action { get; private init; } = null!;
    public string Reason { get; private init; } = null!;
    public Guid PerformedBy { get; private init; }
    public DateTimeOffset PerformedAt { get; private init; }

    private AdminAction()
    {
    }

    internal static AdminAction Create(string action, string reason, Guid actorId, DateTimeOffset now)
        => new() { Action = action, Reason = reason, PerformedBy = actorId, PerformedAt = now };
}
