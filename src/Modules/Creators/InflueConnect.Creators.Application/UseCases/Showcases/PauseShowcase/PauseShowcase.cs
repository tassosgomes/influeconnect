using InflueConnect.Creators.Application.Common;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PauseShowcase;

public sealed class PauseShowcase(ShowcasePublication publication) : IPauseShowcase
{
    private static readonly Action RecordCreatorPause =
        static () => CreatorsTelemetry.RecordShowcasePaused(CreatorsTelemetry.CreatorPauseReason);

    public Task<Result<ShowcaseOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
        => publication.ExecuteAsync(accountId, PauseAndCreateMetric, cancellationToken);

    private static Result<Action?> PauseAndCreateMetric(Showcase showcase, DateTimeOffset now)
    {
        var changed = showcase.Pause(now);
        if (changed.IsFailure)
        {
            return Result.Failure<Action?>(changed.Error);
        }

        return Result.Success(changed.Value ? RecordCreatorPause : null);
    }
}
