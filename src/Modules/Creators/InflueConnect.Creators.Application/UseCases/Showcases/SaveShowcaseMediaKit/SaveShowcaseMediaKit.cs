using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseMediaKit;

public sealed class SaveShowcaseMediaKit(
    IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock,
    ShowcaseOutputReader outputReader) : ISaveShowcaseMediaKit
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(
        SaveShowcaseMediaKitInput input, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.LockShowcaseAsync(input.AccountId, cancellationToken);
        var showcase = await showcases.FindForUpdateAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Result.Failure<ShowcaseOutput>(ShowcaseErrors.NotFound);
        }

        var saved = showcase.SaveMediaKit(input.Works, input.Audience, clock.GetShowcaseTimestamp());
        if (saved.IsFailure)
        {
            return Result.Failure<ShowcaseOutput>(saved.Error);
        }

        var output = await outputReader.ReadAsync(showcase, cancellationToken);
        if (showcase.MediaKit?.Audience is { } audience
            && output.MediaKit.Audience?.Municipalities.Count != audience.MunicipalityCodes.Count)
        {
            return Result.Failure<ShowcaseOutput>(
                Error.BusinessRule("CREATORS_MUNICIPALITY_NOT_FOUND", "The municipality was not found."));
        }

        if (saved.Value)
        {
            await unitOfWork.CommitAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Result.Success(output);
    }
}
