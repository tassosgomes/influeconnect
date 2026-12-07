using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Niches.Common;
using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record ShowcaseOutput(
    Guid Id, string Status, string? PublicName, string? Bio, IReadOnlyList<string> Missing,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public DateTimeOffset? PublishedAt { get; init; }
    public ShowcasePhotoOutput? Photo { get; init; }
    public IReadOnlyList<LinkedNetworkOutput> Networks { get; init; } = [];
    public string? Size { get; init; }
    public bool FollowersInRange { get; init; }
    public MunicipalityOption? BaseCity { get; init; }
    public IReadOnlyList<NicheOutput> Niches { get; init; } = [];
    public string? MainNicheId { get; init; }
    public IReadOnlyList<ShowcasePackageOutput> Packages { get; init; } = [];

    public ShowcaseMediaKitOutput MediaKit { get; init; } = new([], null);

    public ShowcaseOutput WithPositioning(MunicipalityOption? city, IReadOnlyList<Niche> niches, string? mainNicheId)
        => this with
        {
            BaseCity = city,
            Niches = niches.Select(NicheOutput.FromNiche).ToArray(),
            MainNicheId = mainNicheId
        };

    public static ShowcaseOutput FromShowcase(Showcase showcase)
        => new(showcase.Id, showcase.Status, showcase.PublicName, showcase.Bio, showcase.Missing,
            showcase.CreatedAt, showcase.UpdatedAt)
        {
            Networks = showcase.Networks.OrderBy(network => network.Network, StringComparer.Ordinal)
                .Select(network => new LinkedNetworkOutput(
                    network.Network, network.Handle, network.DeclaredFollowers, network.UpdatedAt))
                .ToArray(),
            Packages = showcase.Packages.OrderBy(package => package.CreationOrder)
                .ThenBy(package => package.Id).Select(ShowcasePackageOutput.FromPackage).ToArray(),
            PublishedAt = showcase.PublishedAt,
            Size = showcase.Size,
            FollowersInRange = showcase.FollowersInRange
        };
}
