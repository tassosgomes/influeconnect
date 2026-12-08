using InflueConnect.Accounts.Api.ApiModels.Responses;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.SaveAdvertiserProfile;
using InflueConnect.Accounts.Application.UseCases.AdvertiserSegments.ListAdvertiserSegments;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Accounts.Api.Endpoints;

internal static class AdvertiserProfileEndpoints
{
    public static void MapAdvertiserProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/advertiser-segments", ListAdvertiserSegmentsAsync)
            .WithName("listAdvertiserSegments").AllowAnonymous().ProducesProblem(500);
        endpoints.MapPut("/accounts/me/advertiser-profile", SaveAdvertiserProfileAsync)
            .WithName("saveAdvertiserProfile").RequireAuthorization()
            .Produces<AdvertiserProfileOutput>().ProducesValidationProblem()
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(422).ProducesProblem(500);
    }

    private static async Task<AdvertiserSegmentListResponse> ListAdvertiserSegmentsAsync(
        IListAdvertiserSegments useCase, CancellationToken cancellationToken)
        => new(await useCase.ExecuteAsync(cancellationToken));

    private static async Task<IResult> SaveAdvertiserProfileAsync(
        SaveAdvertiserProfileRequest request, ISaveAdvertiserProfile useCase, HttpContext context)
    {
        var result = await useCase.ExecuteAsync(
            new(AccountSubject.Read(context.User), request), context.RequestAborted);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
    }

    private sealed record AdvertiserSegmentListResponse(IReadOnlyList<AdvertiserSegmentOption> Data);
}
