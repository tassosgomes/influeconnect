using InflueConnect.Creators.Application.Common;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.StartShowcase;

public sealed class StartShowcase(
    IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock) : IStartShowcase
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var showcase = Showcase.Start(accountId, clock.GetShowcaseTimestamp());
        showcases.Add(showcase);

        if (!await unitOfWork.TryCommitShowcaseCreationAsync(cancellationToken))
        {
            return Result.Failure<ShowcaseOutput>(Error.Conflict(
                "CREATORS_SHOWCASE_ALREADY_EXISTS", "This account already has a showcase."));
        }

        CreatorsTelemetry.RecordShowcaseStarted();
        return Result.Success(ShowcaseOutput.FromShowcase(showcase));
    }
}
