using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.CreateShowcasePackage;

public sealed class CreateShowcasePackage(ShowcasePackageMutation mutation) : ICreateShowcasePackage
{
    public Task<Result<ShowcasePackageOutput>> ExecuteAsync(CreateShowcasePackageInput input, CancellationToken cancellationToken)
        => mutation.CreateAsync(input.AccountId, (showcase, now) =>
        {
            var details = input.Fields.Validate();
            return details.IsSuccess
                ? showcase.AddPackage(details.Value, now)
                : Result.Failure<ShowcasePackage>(details.Error);
        }, cancellationToken);
}
