using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record ShowcaseOutput(
    Guid Id, string Status, string? PublicName, string? Bio, IReadOnlyList<string> Missing,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public IReadOnlyList<LinkedNetworkOutput> Networks { get; init; } = [];
    public string? Size { get; init; }
    public bool FollowersInRange { get; init; }

    public static ShowcaseOutput FromShowcase(Showcase showcase)
        => new(showcase.Id, showcase.Status, showcase.PublicName, showcase.Bio, showcase.Missing,
            showcase.CreatedAt, showcase.UpdatedAt)
        {
            Networks = showcase.Networks.OrderBy(network => network.Network, StringComparer.Ordinal)
                .Select(network => new LinkedNetworkOutput(
                    network.Network, network.Handle, network.DeclaredFollowers, network.UpdatedAt))
                .ToArray(),
            Size = showcase.Size,
            FollowersInRange = showcase.FollowersInRange
        };
}
