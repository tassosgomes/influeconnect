using System.Diagnostics.Metrics;
using InflueConnect.Accounts.Contracts;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Observability;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PublishShowcase;

public sealed class PublishShowcase(ShowcasePublication publication,
    IAccountsModuleContract accounts) : IPublishShowcase
{
    private static readonly Counter<long> Transitions =
        InflueConnectTelemetry.Meter.CreateCounter<long>("creators.showcases_published", "{showcase}");

    public async Task<Result<ShowcaseOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var state = await accounts.GetAccessStateAsync(accountId, cancellationToken);
        if (state?.EmailConfirmed != true)
        {
            return Result.Failure<ShowcaseOutput>(Error.Forbidden(
                AccountAccessState.EmailNotConfirmedCode, "Confirm your email before publishing."));
        }

        return await publication.ExecuteAsync(accountId, static (showcase, now) => showcase.Publish(now),
            Transitions, cancellationToken);
    }
}
