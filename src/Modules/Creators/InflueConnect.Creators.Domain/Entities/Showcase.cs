using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Domain.Entities;

public sealed class Showcase : AggregateRoot
{
    private const string Draft = "draft";

    private static readonly IReadOnlyList<string> DraftMissing = Array.AsReadOnly(
        new[] { "publicName", "photo", "bio", "network", "baseCity", "mainNiche", "activePackage" });
    private static readonly IReadOnlyList<string> ProfileSavedMissing = Array.AsReadOnly(
        DraftMissing.Where(field => field is not ("publicName" or "bio")).ToArray());

    private Showcase() { }

    public Guid AccountId { get; private set; }
    public string Status { get; private set; } = Draft;
    public string? PublicName { get; private set; }
    public string? Bio { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyList<string> Missing => PublicName is null ? DraftMissing : ProfileSavedMissing;

    public void SaveProfile(ShowcaseProfile profile, DateTimeOffset now)
    {
        PublicName = profile.PublicName;
        Bio = profile.Bio;
        UpdatedAt = now;
    }

    public static Showcase Start(Guid accountId, DateTimeOffset now) => new()
    {
        AccountId = accountId,
        CreatedAt = now,
        UpdatedAt = now
    };
}
