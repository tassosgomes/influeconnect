using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.DeleteShowcasePackage;

public sealed class DeleteShowcasePackage(ShowcasePackageMutation mutation) : IDeleteShowcasePackage
{
    public Task<Result<ShowcasePackageOutput>> ExecuteAsync(ShowcasePackageTarget input, CancellationToken cancellationToken)
        => mutation.ChangeAsync(input.AccountId,
            (showcase, now) => showcase.DeletePackage(input.PackageId, now), cancellationToken);
}
