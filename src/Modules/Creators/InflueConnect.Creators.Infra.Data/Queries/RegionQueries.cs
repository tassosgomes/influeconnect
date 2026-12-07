using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Queries;

public sealed class RegionQueries(CreatorsDbContext dbContext) : IRegionQueries
{
    public async Task<IReadOnlyList<RegionOption>> ListStatesAsync(CancellationToken cancellationToken)
        => await dbContext.Set<State>().OrderBy(state => state.Name).ThenBy(state => state.Code)
            .Select(state => new RegionOption(state.Code, state.Name)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RegionOption>> ListMunicipalitiesAsync(
        string stateCode, CancellationToken cancellationToken)
        => await dbContext.Set<Municipality>().Where(municipality => municipality.StateCode == stateCode)
            .OrderBy(municipality => municipality.Name).ThenBy(municipality => municipality.Code)
            .Select(municipality => new RegionOption(municipality.Code, municipality.Name)).ToListAsync(cancellationToken);

    public Task<MunicipalityOption?> FindMunicipalityAsync(string municipalityCode, CancellationToken cancellationToken)
        => dbContext.Set<Municipality>().Where(municipality => municipality.Code == municipalityCode)
            .Select(municipality => new MunicipalityOption(municipality.Code, municipality.Name, municipality.StateCode))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<string?> FindStateNameAsync(string stateCode, CancellationToken cancellationToken)
        => dbContext.Set<State>().Where(state => state.Code == stateCode)
            .Select(state => state.Name).SingleOrDefaultAsync(cancellationToken);

    public Task<string?> FindMunicipalityNameAsync(
        string stateCode, string municipalityCode, CancellationToken cancellationToken)
        => dbContext.Set<Municipality>()
            .Where(municipality => municipality.StateCode == stateCode && municipality.Code == municipalityCode)
            .Select(municipality => municipality.Name).SingleOrDefaultAsync(cancellationToken);
}
