using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PauseShowcasePackage;

public sealed class PauseShowcasePackage(ShowcasePackageMutation mutation) : IPauseShowcasePackage
{
    public Task<Result<ShowcasePackageOutput>> ExecuteAsync(ShowcasePackageTarget input, CancellationToken cancellationToken)
        => mutation.ChangeAsync(input.AccountId,
            (showcase, now) => showcase.PausePackage(input.PackageId, now), cancellationToken);
}
