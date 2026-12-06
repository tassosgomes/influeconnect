using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Contracts;

namespace InflueConnect.Creators.Application;

public sealed class RegionLabels(IRegionQueries regions) : ICreatorsModuleContract
{
    public async Task<string?> GetRegionLabelAsync(
        string stateCode, string? municipalityCode, CancellationToken cancellationToken)
    {
        if (municipalityCode is null)
        {
            return await regions.FindStateNameAsync(stateCode, cancellationToken);
        }

        var name = await regions.FindMunicipalityNameAsync(stateCode, municipalityCode, cancellationToken);
        return name is null ? null : $"{name} - {stateCode}";
    }
}
