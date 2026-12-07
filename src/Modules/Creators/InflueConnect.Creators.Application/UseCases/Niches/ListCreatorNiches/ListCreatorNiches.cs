using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Niches.Common;

namespace InflueConnect.Creators.Application.UseCases.Niches.ListCreatorNiches;

public sealed class ListCreatorNiches(INicheQueries niches) : IListCreatorNiches
{
    public async Task<IReadOnlyList<NicheOutput>> ExecuteAsync(CancellationToken cancellationToken)
        => (await niches.ListActiveAsync(cancellationToken)).Select(NicheOutput.FromNiche).ToArray();
}
