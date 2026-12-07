using InflueConnect.Creators.Api.ApiModels.Requests;
using InflueConnect.Creators.Api.ApiModels.Responses;
using InflueConnect.Creators.Application.UseCases.Showcases.GetMyShowcase;
using InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseProfile;
using InflueConnect.Creators.Application.UseCases.Showcases.StartShowcase;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Creators.Api.Endpoints;

internal static class ShowcaseEndpoints
{
    private const string GetMyShowcaseRoute = "getMyShowcase";

    public static void MapShowcaseEndpoints(this IEndpointRouteBuilder endpoints, string creatorPolicy)
    {
        var showcase = endpoints.MapGroup("/showcases/me").WithTags("Showcase").RequireAuthorization(creatorPolicy);
        showcase.MapPost("", StartAsync).WithName("startShowcase")
            .Produces<ShowcaseResponse>(StatusCodes.Status201Created)
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(409).ProducesProblem(500);
        showcase.MapGet("", GetAsync).WithName(GetMyShowcaseRoute)
            .Produces<ShowcaseResponse>()
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(500);
        showcase.MapPut("/profile", SaveProfileAsync).WithName("saveShowcaseProfile")
            .Produces<ShowcaseResponse>()
            .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404)
            .ProducesProblem(422).ProducesProblem(500);
    }

    private static async Task<IResult> StartAsync(
        HttpContext context, IStartShowcase useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(AccountSubject.Read(context.User), cancellationToken);
        return result.IsSuccess
            ? TypedResults.CreatedAtRoute(ShowcaseResponse.FromOutput(result.Value), GetMyShowcaseRoute)
            : result.ToProblemResult(context);
    }

    private static async Task<IResult> GetAsync(
        HttpContext context, IGetMyShowcase useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(AccountSubject.Read(context.User), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(ShowcaseResponse.FromOutput(result.Value))
            : result.ToProblemResult(context);
    }

    private static async Task<IResult> SaveProfileAsync(
        ShowcaseProfileRequest request, HttpContext context, ISaveShowcaseProfile useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(
            new(AccountSubject.Read(context.User), request.PublicName, request.Bio), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(ShowcaseResponse.FromOutput(result.Value))
            : result.ToProblemResult(context);
    }
}
