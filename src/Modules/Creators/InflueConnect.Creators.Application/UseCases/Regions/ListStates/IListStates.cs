using InflueConnect.Creators.Application.Interfaces;

namespace InflueConnect.Creators.Application.UseCases.Regions.ListStates;

public interface IListStates
{
    Task<IReadOnlyList<RegionOption>> ExecuteAsync(CancellationToken cancellationToken);
}
