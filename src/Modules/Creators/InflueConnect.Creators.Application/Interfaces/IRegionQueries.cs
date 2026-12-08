namespace InflueConnect.Creators.Application.Interfaces;

public interface IRegionQueries
{
    Task<IReadOnlyList<RegionOption>> ListStatesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<RegionOption>> ListMunicipalitiesAsync(string stateCode, CancellationToken cancellationToken);
    Task<MunicipalityOption?> FindMunicipalityAsync(string municipalityCode, CancellationToken cancellationToken);
    Task<string?> FindStateNameAsync(string stateCode, CancellationToken cancellationToken);
    Task<string?> FindMunicipalityNameAsync(string stateCode, string municipalityCode, CancellationToken cancellationToken);
}
