using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Domain.Entities;

public sealed class Showcase : AggregateRoot
{
    private const string Draft = "draft";

    private static readonly IReadOnlyList<string> DraftMissing = Array.AsReadOnly(
        new[] { "publicName", "photo", "bio", "network", "baseCity", "mainNiche", "activePackage" });
    private readonly List<ShowcaseNetwork> _networks = [];

    private const int MinFollowers = 1_000;
    private const int MicroFollowers = 10_000;
    private const int MaxFollowers = 100_000;

    private Showcase() { }

    public Guid AccountId { get; private set; }
    public string Status { get; private set; } = Draft;
    public string? PublicName { get; private set; }
    public string? Bio { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyList<ShowcaseNetwork> Networks => _networks.AsReadOnly();
    public IReadOnlyList<string> Missing => DraftMissing.Where(item => item switch
    {
        "publicName" => PublicName is null,
        "bio" => Bio is null,
        "network" => _networks.Count == 0,
        _ => true
    }).ToArray();

    public string? Size
    {
        get
        {
            var largest = _networks.Count == 0 ? 0 : _networks.Max(network => network.DeclaredFollowers);
            return largest switch
            {
                >= MinFollowers and < MicroFollowers => "nano",
                >= MicroFollowers and <= MaxFollowers => "micro",
                _ => null
            };
        }
    }

    public bool FollowersInRange => Size is not null;

    public void SaveProfile(ShowcaseProfile profile, DateTimeOffset now)
    {
        PublicName = profile.PublicName;
        Bio = profile.Bio;
        UpdatedAt = now;
    }

    public bool SaveNetworks(ShowcaseNetworkList replacement, DateTimeOffset now)
    {
        var changed = false;
        foreach (var existing in _networks.ToArray())
        {
            if (replacement.Networks.All(item => item.Network != existing.Network))
            {
                _networks.Remove(existing);
                RaiseEvent(new ShowcaseNetworkChanged(Id, AccountId, existing.Network));
                changed = true;
            }
        }

        foreach (var details in replacement.Networks)
        {
            var existing = _networks.Find(item => item.Network == details.Network);
            if (existing is null)
            {
                _networks.Add(ShowcaseNetwork.Create(details, now));
            }
            else if (!existing.Matches(details))
            {
                existing.Update(details, now);
            }
            else
            {
                continue;
            }

            RaiseEvent(new ShowcaseNetworkChanged(Id, AccountId, details.Network));
            changed = true;
        }

        if (changed)
        {
            UpdatedAt = now;
        }

        return changed;
    }

    public static Showcase Start(Guid accountId, DateTimeOffset now) => new()
    {
        AccountId = accountId,
        CreatedAt = now,
        UpdatedAt = now
    };
}
