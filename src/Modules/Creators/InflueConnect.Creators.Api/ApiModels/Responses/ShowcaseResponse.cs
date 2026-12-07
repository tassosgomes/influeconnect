using InflueConnect.Creators.Application.UseCases.Showcases.Common;

namespace InflueConnect.Creators.Api.ApiModels.Responses;

internal sealed record ShowcaseResponse(
    Guid Id, string Status, IReadOnlyList<string> Missing, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public string? PublicName { get; init; }
    public string? Bio { get; init; }
    public object? Photo { get; init; }
    public IReadOnlyList<LinkedNetworkOutput> Networks { get; init; } = [];
    public string? Size { get; init; }
    public bool FollowersInRange { get; init; }
    public object? BaseCity { get; init; }
    public IReadOnlyList<object> Niches { get; init; } = [];
    public string? MainNicheId { get; init; }
    public IReadOnlyList<object> Packages { get; init; } = [];
    public MediaKitResponse MediaKit { get; init; } = new([], null);
    public DateTimeOffset? PublishedAt { get; init; }

    public static ShowcaseResponse FromOutput(ShowcaseOutput output)
        => new(output.Id, output.Status, output.Missing, output.CreatedAt, output.UpdatedAt)
        {
            PublicName = output.PublicName,
            Bio = output.Bio,
            Networks = output.Networks,
            Size = output.Size,
            FollowersInRange = output.FollowersInRange
        };

    internal sealed record MediaKitResponse(IReadOnlyList<object> Works, object? Audience);
}
