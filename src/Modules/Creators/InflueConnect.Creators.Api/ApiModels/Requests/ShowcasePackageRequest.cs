using InflueConnect.Creators.Application.UseCases.Showcases.Common;

namespace InflueConnect.Creators.Api.ApiModels.Requests;

internal sealed record ShowcasePackageRequest(string? Title, string? Network, string? Description, int? PriceInCents)
{
    public PackageFieldsInput ToInput() => new(Title, Network, Description, PriceInCents);
}
