using System.Diagnostics.Metrics;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed class ShowcasePublication(
    IShowcaseRepository showcases, ICreatorsUnitOfWork unitOfWork, TimeProvider clock, ShowcaseOutputReader outputReader)
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(
        Guid accountId, Func<Showcase, DateTimeOffset, Result<bool>> transition, Counter<long> counter,
        CancellationToken cancellationToken)
    {
        Showcase showcase;
        await using (var transaction = await unitOfWork.LockShowcaseAsync(accountId, cancellationToken))
        {
            var current = await showcases.FindForUpdateAsync(accountId, cancellationToken);
            if (current is null)
            {
                return Result.Failure<ShowcaseOutput>(ShowcaseErrors.NotFound);
            }

            showcase = current;
            var changed = transition(showcase, clock.GetShowcaseTimestamp());
            if (changed.IsFailure)
            {
                return Result.Failure<ShowcaseOutput>(changed.Error);
            }

            if (changed.Value)
            {
                await unitOfWork.CommitAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                counter.Add(1);
            }
        }

        return Result.Success(await outputReader.ReadAsync(showcase, cancellationToken));
    }
}
