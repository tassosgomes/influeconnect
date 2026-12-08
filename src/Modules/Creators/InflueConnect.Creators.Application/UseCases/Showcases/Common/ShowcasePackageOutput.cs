using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record ShowcasePackageOutput(
    Guid Id, string Title, string Network, string Description, int PriceInCents, string Status)
{
    public static ShowcasePackageOutput FromPackage(ShowcasePackage package)
        => new(package.Id, package.Title, package.Network, package.Description, package.PriceInCents,
            package.IsActive ? "active" : "paused");
}
