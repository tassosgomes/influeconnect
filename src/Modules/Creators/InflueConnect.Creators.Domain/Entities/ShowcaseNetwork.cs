using InflueConnect.Creators.Domain.ValueObjects;

namespace InflueConnect.Creators.Domain.Entities;

public sealed class ShowcaseNetwork
{
    private ShowcaseNetwork() { }

    public string Network { get; private set; } = null!;
    public string Handle { get; private set; } = null!;
    public int DeclaredFollowers { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    internal static ShowcaseNetwork Create(ShowcaseNetworkDetails details, DateTimeOffset now)
    {
        var network = new ShowcaseNetwork { Network = details.Network };
        network.Update(details, now);
        return network;
    }

    internal bool Matches(ShowcaseNetworkDetails details)
        => Handle == details.Handle && DeclaredFollowers == details.DeclaredFollowers;

    internal void Update(ShowcaseNetworkDetails replacement, DateTimeOffset now)
    {
        Handle = replacement.Handle;
        DeclaredFollowers = replacement.DeclaredFollowers;
        UpdatedAt = now;
    }
}
