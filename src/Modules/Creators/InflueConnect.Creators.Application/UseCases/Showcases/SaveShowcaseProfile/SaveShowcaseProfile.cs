using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseProfile;

public sealed class SaveShowcaseProfile(
    IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock,
    ShowcaseOutputReader outputReader) : ISaveShowcaseProfile
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(
        SaveShowcaseProfileInput input, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.LockShowcaseAsync(input.AccountId, cancellationToken);
        var showcase = await showcases.FindForUpdateAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Result.Failure<ShowcaseOutput>(ShowcaseErrors.NotFound);
        }

        var profile = ShowcaseProfile.Create(input.PublicName, input.Bio);
        if (profile.IsFailure)
        {
            return Result.Failure<ShowcaseOutput>(profile.Error);
        }

        var saved = showcase.SaveProfile(profile.Value, clock.GetShowcaseTimestamp());
        if (saved.IsFailure)
        {
            return Result.Failure<ShowcaseOutput>(saved.Error);
        }

        if (saved.Value)
        {
            showcases.MarkProfileUpdated(showcase);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Result.Success(await outputReader.ReadAsync(showcase, cancellationToken));
    }
}
