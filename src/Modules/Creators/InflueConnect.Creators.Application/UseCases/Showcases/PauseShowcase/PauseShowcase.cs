using System.Diagnostics.Metrics;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Observability;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PauseShowcase;

public sealed class PauseShowcase(ShowcasePublication publication) : IPauseShowcase
{
    private static readonly Counter<long> Transitions =
        InflueConnectTelemetry.Meter.CreateCounter<long>("creators.showcases_paused", "{showcase}");

    public Task<Result<ShowcaseOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
        => publication.ExecuteAsync(accountId, static (showcase, now) => showcase.Pause(now),
            Transitions, cancellationToken);
}
