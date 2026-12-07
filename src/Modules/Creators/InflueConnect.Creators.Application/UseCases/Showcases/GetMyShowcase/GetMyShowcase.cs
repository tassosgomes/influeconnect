using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.GetMyShowcase;

public sealed class GetMyShowcase(IShowcaseRepository showcases) : IGetMyShowcase
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var showcase = await showcases.FindByAccountIdAsync(accountId, cancellationToken);
        return showcase is null
            ? Result.Failure<ShowcaseOutput>(Error.NotFound(
                "CREATORS_SHOWCASE_NOT_FOUND", "This account has not started a showcase."))
            : Result.Success(ShowcaseOutput.FromShowcase(showcase));
    }
}
