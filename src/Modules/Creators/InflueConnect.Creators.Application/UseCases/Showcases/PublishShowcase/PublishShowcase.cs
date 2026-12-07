using InflueConnect.Accounts.Contracts;
using InflueConnect.Creators.Application.Common;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PublishShowcase;

public sealed class PublishShowcase(ShowcasePublication publication,
    IAccountsModuleContract accounts) : IPublishShowcase
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var state = await accounts.GetAccessStateAsync(accountId, cancellationToken);
        if (state?.EmailConfirmed != true)
        {
            return Result.Failure<ShowcaseOutput>(Error.Forbidden(
                AccountAccessState.EmailNotConfirmedCode, "Confirm your email before publishing."));
        }

        return await publication.ExecuteAsync(accountId, PublishAndCreateMetric, cancellationToken);
    }

    private static Result<Action?> PublishAndCreateMetric(Showcase showcase, DateTimeOffset now)
    {
        var isFirstPublication = showcase.FirstPublishedAt is null;
        var changed = showcase.Publish(now);
        if (changed.IsFailure)
        {
            return Result.Failure<Action?>(changed.Error);
        }

        Action? recordMetric = changed.Value
            ? () => CreatorsTelemetry.RecordShowcasePublished(isFirstPublication)
            : null;
        return Result.Success(recordMetric);
    }
}
