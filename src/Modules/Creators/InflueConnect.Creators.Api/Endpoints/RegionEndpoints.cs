using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Regions.ListMunicipalities;
using InflueConnect.Creators.Application.UseCases.Regions.ListStates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Creators.Api.Endpoints;

internal static class RegionEndpoints
{
    public static void MapRegionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var states = endpoints.MapGroup("/regions/states").AllowAnonymous();
        states.MapGet("", ListStatesAsync).WithName("listStates").ProducesProblem(500);
        states.MapGet("/{stateCode}/municipalities", ListMunicipalitiesAsync)
            .WithName("listMunicipalities").ProducesProblem(404).ProducesProblem(500);
    }

    private static async Task<RegionListResponse> ListStatesAsync(IListStates useCase, CancellationToken cancellationToken)
        => new(await useCase.ExecuteAsync(cancellationToken));

    private static async Task<RegionListResponse> ListMunicipalitiesAsync(
        string stateCode, IListMunicipalities useCase, CancellationToken cancellationToken)
        => new(await useCase.ExecuteAsync(stateCode, cancellationToken));

    private sealed record RegionListResponse(IReadOnlyList<RegionOption> Data);
}
