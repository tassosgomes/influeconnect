using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record PackageFieldsInput(string? Title, string? Network, string? Description, int? PriceInCents)
{
    public Result<ShowcasePackageDetails> Validate()
        => ShowcasePackageDetails.Create(Title, Network, Description, PriceInCents);
}
