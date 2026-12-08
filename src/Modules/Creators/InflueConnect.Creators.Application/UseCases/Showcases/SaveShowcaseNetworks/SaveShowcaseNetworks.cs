using InflueConnect.Creators.Application.Common;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseNetworks;

public sealed class SaveShowcaseNetworks(
    IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock,
    ShowcaseOutputReader outputReader) : ISaveShowcaseNetworks
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(
        SaveShowcaseNetworksInput input, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.LockShowcaseAsync(input.AccountId, cancellationToken);
        var showcase = await showcases.FindForUpdateAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Result.Failure<ShowcaseOutput>(ShowcaseErrors.NotFound);
        }

        var networks = ShowcaseNetworkList.Create(input.Networks);
        if (networks.IsFailure)
        {
            return Result.Failure<ShowcaseOutput>(networks.Error);
        }

        var wasPublished = string.Equals(showcase.Status, "published", StringComparison.Ordinal);
        var saved = showcase.SaveNetworks(networks.Value, clock.GetShowcaseTimestamp(), input.ConfirmPause);
        if (saved.IsFailure)
        {
            return Result.Failure<ShowcaseOutput>(saved.Error);
        }

        if (saved.Value)
        {
            await unitOfWork.CommitAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        if (wasPublished && string.Equals(showcase.Status, "paused", StringComparison.Ordinal))
        {
            CreatorsTelemetry.RecordShowcasePaused(CreatorsTelemetry.FollowersOutOfRangePauseReason);
        }

        return Result.Success(await outputReader.ReadAsync(showcase, cancellationToken));
    }
}
