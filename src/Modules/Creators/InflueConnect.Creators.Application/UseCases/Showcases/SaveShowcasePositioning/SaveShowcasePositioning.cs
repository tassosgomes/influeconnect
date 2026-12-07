using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcasePositioning;

public sealed class SaveShowcasePositioning(
    IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock,
    IRegionQueries regions, INicheQueries niches, ShowcaseOutputReader outputReader) : ISaveShowcasePositioning
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(
        SaveShowcasePositioningInput input, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.LockShowcaseAsync(input.AccountId, cancellationToken);
        var showcase = await showcases.FindForUpdateAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Result.Failure<ShowcaseOutput>(ShowcaseErrors.NotFound);
        }

        var positioning = ShowcasePositioning.Create(input.MunicipalityCode, input.NicheIds, input.MainNicheId);
        if (positioning.IsFailure)
        {
            return Result.Failure<ShowcaseOutput>(positioning.Error);
        }

        var city = await regions.FindMunicipalityAsync(positioning.Value.MunicipalityCode, cancellationToken);
        if (city is null)
        {
            return Result.Failure<ShowcaseOutput>(
                Error.BusinessRule("CREATORS_MUNICIPALITY_NOT_FOUND", "The municipality was not found."));
        }

        var catalog = await niches.ListByIdsAsync(positioning.Value.NicheIds, cancellationToken);
        var updated = showcase.SavePositioning(positioning.Value, catalog, clock.GetShowcaseTimestamp());
        if (updated.IsFailure)
        {
            return Result.Failure<ShowcaseOutput>(updated.Error);
        }

        if (updated.Value)
        {
            await unitOfWork.CommitAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        var output = await outputReader.ReadBaseAsync(showcase, cancellationToken);
        return Result.Success(output.WithPositioning(city, catalog, showcase.MainNicheId));
    }
}
