using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record ShowcaseOutput(
    Guid Id, string Status, IReadOnlyList<string> Missing, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static ShowcaseOutput FromShowcase(Showcase showcase)
        => new(showcase.Id, showcase.Status, showcase.Missing, showcase.CreatedAt, showcase.UpdatedAt);
}
