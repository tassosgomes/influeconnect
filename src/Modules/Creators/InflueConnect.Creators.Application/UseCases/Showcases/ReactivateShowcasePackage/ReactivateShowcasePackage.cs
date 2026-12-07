using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.ReactivateShowcasePackage;

public sealed class ReactivateShowcasePackage(ShowcasePackageMutation mutation) : IReactivateShowcasePackage
{
    public Task<Result<ShowcasePackageOutput>> ExecuteAsync(ShowcasePackageTarget input, CancellationToken cancellationToken)
        => mutation.ChangeAsync(input.AccountId,
            (showcase, now) => showcase.ReactivatePackage(input.PackageId, now), cancellationToken);
}
