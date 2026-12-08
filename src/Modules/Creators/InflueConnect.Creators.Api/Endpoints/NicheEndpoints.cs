using InflueConnect.Creators.Application.UseCases.Niches.Common;
using InflueConnect.Creators.Application.UseCases.Niches.ListCreatorNiches;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Creators.Api.Endpoints;

internal static class NicheEndpoints
{
    public static void MapNicheEndpoints(this IEndpointRouteBuilder endpoints)
        => endpoints.MapGet("/creator-niches", ListAsync).WithName("listCreatorNiches")
            .WithTags("Reference").AllowAnonymous().ProducesProblem(500);

    private static async Task<NicheListResponse> ListAsync(IListCreatorNiches useCase, CancellationToken cancellationToken)
        => new(await useCase.ExecuteAsync(cancellationToken));

    private sealed record NicheListResponse(IReadOnlyList<NicheOutput> Data);
}
