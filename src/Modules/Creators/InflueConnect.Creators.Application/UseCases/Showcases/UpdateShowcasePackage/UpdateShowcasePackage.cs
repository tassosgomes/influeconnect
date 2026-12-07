using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.UpdateShowcasePackage;

public sealed class UpdateShowcasePackage(ShowcasePackageMutation mutation) : IUpdateShowcasePackage
{
    public Task<Result<ShowcasePackageOutput>> ExecuteAsync(UpdateShowcasePackageInput input, CancellationToken cancellationToken)
        => mutation.ChangeAsync(input.Target.AccountId, (showcase, now) =>
        {
            if (!showcase.Packages.Any(package => package.Id == input.Target.PackageId))
            {
                return Result.Failure<ShowcasePackage>(Showcase.PackageNotFound);
            }

            var details = input.Fields.Validate();
            return details.IsSuccess
                ? showcase.UpdatePackage(input.Target.PackageId, details.Value, now)
                : Result.Failure<ShowcasePackage>(details.Error);
        }, cancellationToken);
}
