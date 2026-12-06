using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.SharedKernel.Exceptions;

namespace InflueConnect.Creators.Application.UseCases.Regions.ListMunicipalities;

public sealed class ListMunicipalities(IRegionQueries regions) : IListMunicipalities
{
    public async Task<IReadOnlyList<RegionOption>> ExecuteAsync(string stateCode, CancellationToken cancellationToken)
    {
        if (await regions.FindStateNameAsync(stateCode, cancellationToken) is null)
        {
            throw new NotFoundException("CREATORS_STATE_NOT_FOUND", "The state was not found.");
        }

        return await regions.ListMunicipalitiesAsync(stateCode, cancellationToken);
    }
}
