using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed class ShowcasePackageMutation(IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock)
{
    public Task<Result<ShowcasePackageOutput>> CreateAsync(
        Guid accountId, Func<Showcase, DateTimeOffset, Result<ShowcasePackage>> create, CancellationToken cancellationToken)
        => ExecuteAsync(accountId, create, ShowcaseErrors.NotFound, cancellationToken);

    public Task<Result<ShowcasePackageOutput>> ChangeAsync(
        Guid accountId, Func<Showcase, DateTimeOffset, Result<ShowcasePackage>> change, CancellationToken cancellationToken)
        => ExecuteAsync(accountId, change, Showcase.PackageNotFound, cancellationToken);

    private async Task<Result<ShowcasePackageOutput>> ExecuteAsync(
        Guid accountId, Func<Showcase, DateTimeOffset, Result<ShowcasePackage>> change,
        Error notFound, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.LockShowcaseAsync(accountId, cancellationToken);
        var showcase = await showcases.FindForUpdateAsync(accountId, cancellationToken);
        if (showcase is null)
        {
            return Result.Failure<ShowcasePackageOutput>(notFound);
        }

        var changed = change(showcase, clock.GetShowcaseTimestamp());
        if (changed.IsFailure)
        {
            return Result.Failure<ShowcasePackageOutput>(changed.Error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success(ShowcasePackageOutput.FromPackage(changed.Value));
    }
}
