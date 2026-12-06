using InflueConnect.Creators.Application.Interfaces;

namespace InflueConnect.Creators.Application.UseCases.Regions.ListStates;

public sealed class ListStates(IRegionQueries regions) : IListStates
{
    public Task<IReadOnlyList<RegionOption>> ExecuteAsync(CancellationToken cancellationToken)
        => regions.ListStatesAsync(cancellationToken);
}
