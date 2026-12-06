using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class TermsAcceptance : Entity
{
    public string Version { get; private init; } = null!;
    public DateTimeOffset AcceptedAt { get; private init; }
    public bool IsOperational { get; private init; }

    private TermsAcceptance()
    {
    }

    internal static TermsAcceptance Create(string version, DateTimeOffset acceptedAt)
        => new() { Version = version, AcceptedAt = acceptedAt };

    internal static TermsAcceptance RecordOperationalAcceptance(string version, DateTimeOffset acceptedAt)
        => new() { Version = version, AcceptedAt = acceptedAt, IsOperational = true };
}
