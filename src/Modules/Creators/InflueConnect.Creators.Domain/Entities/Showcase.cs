using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Domain.Entities;

public sealed class Showcase : AggregateRoot
{
    private const string Draft = "draft";

    private static readonly IReadOnlyList<string> DraftMissing = Array.AsReadOnly(
        new[] { "publicName", "photo", "bio", "network", "baseCity", "mainNiche", "activePackage" });

    private Showcase() { }

    public Guid AccountId { get; private set; }
    public string Status { get; private set; } = Draft;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyList<string> Missing => DraftMissing;

    public static Showcase Start(Guid accountId, DateTimeOffset now) => new()
    {
        AccountId = accountId,
        CreatedAt = now,
        UpdatedAt = now
    };
}
