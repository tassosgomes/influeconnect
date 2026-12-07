using System.Diagnostics.Metrics;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.SharedKernel.Observability;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.StartShowcase;

public sealed class StartShowcase(
    IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock) : IStartShowcase
{
    private static readonly Counter<long> ShowcasesStarted =
        InflueConnectTelemetry.Meter.CreateCounter<long>("creators.showcases_started", "{showcase}");

    public async Task<Result<ShowcaseOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        // Match PostgreSQL's microsecond precision in both the create and read responses.
        var showcase = Showcase.Start(accountId, now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond)));
        showcases.Add(showcase);

        if (!await unitOfWork.TryCommitShowcaseCreationAsync(cancellationToken))
        {
            return Result.Failure<ShowcaseOutput>(Error.Conflict(
                "CREATORS_SHOWCASE_ALREADY_EXISTS", "This account already has a showcase."));
        }

        ShowcasesStarted.Add(1);
        return Result.Success(ShowcaseOutput.FromShowcase(showcase));
    }
}
