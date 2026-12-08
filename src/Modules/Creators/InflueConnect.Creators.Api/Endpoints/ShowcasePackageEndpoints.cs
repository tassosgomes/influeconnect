using InflueConnect.Creators.Api.ApiModels.Requests;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Application.UseCases.Showcases.CreateShowcasePackage;
using InflueConnect.Creators.Application.UseCases.Showcases.DeleteShowcasePackage;
using InflueConnect.Creators.Application.UseCases.Showcases.PauseShowcasePackage;
using InflueConnect.Creators.Application.UseCases.Showcases.ReactivateShowcasePackage;
using InflueConnect.Creators.Application.UseCases.Showcases.UpdateShowcasePackage;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using InflueConnect.SharedKernel.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Creators.Api.Endpoints;

internal static class ShowcasePackageEndpoints
{
    private const string Route = "/showcases/me/packages";

    public static void MapShowcasePackageEndpoints(this IEndpointRouteBuilder endpoints, string creatorPolicy)
    {
        var packages = endpoints.MapGroup(Route).WithTags("Packages").RequireAuthorization(creatorPolicy)
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(500);
        packages.MapPost("", CreateAsync).WithName("createPackage")
            .Produces<ShowcasePackageOutput>(201).ProducesProblem(400).ProducesProblem(422);
        packages.MapPut("/{packageId:guid}", UpdateAsync).WithName("updatePackage")
            .Produces<ShowcasePackageOutput>().ProducesProblem(400).ProducesProblem(422);
        packages.MapPost("/{packageId:guid}/pause", PauseAsync).WithName("pausePackage")
            .Produces<ShowcasePackageOutput>().ProducesProblem(422);
        packages.MapPost("/{packageId:guid}/reactivate", ReactivateAsync).WithName("reactivatePackage")
            .Produces<ShowcasePackageOutput>();
        packages.MapDelete("/{packageId:guid}", DeleteAsync).WithName("deletePackage").Produces(204).ProducesProblem(422);
    }

    private static async Task<IResult> CreateAsync(
        ShowcasePackageRequest request, HttpContext context, ICreateShowcasePackage useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(new(AccountSubject.Read(context.User), request.ToInput()), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Created($"/api/v1{Route}/{result.Value.Id}", result.Value)
            : result.ToProblemResult(context);
    }

    private static async Task<IResult> UpdateAsync(
        Guid packageId, ShowcasePackageRequest request, HttpContext context, IUpdateShowcasePackage useCase,
        CancellationToken cancellationToken)
        => PackageResult(await useCase.ExecuteAsync(new(Target(context, packageId), request.ToInput()), cancellationToken), context);

    private static async Task<IResult> PauseAsync(
        Guid packageId, HttpContext context, IPauseShowcasePackage useCase, CancellationToken cancellationToken)
        => PackageResult(await useCase.ExecuteAsync(Target(context, packageId), cancellationToken), context);

    private static async Task<IResult> ReactivateAsync(
        Guid packageId, HttpContext context, IReactivateShowcasePackage useCase, CancellationToken cancellationToken)
        => PackageResult(await useCase.ExecuteAsync(Target(context, packageId), cancellationToken), context);

    private static async Task<IResult> DeleteAsync(
        Guid packageId, HttpContext context, IDeleteShowcasePackage useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(Target(context, packageId), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemResult(context);
    }

    private static ShowcasePackageTarget Target(HttpContext context, Guid packageId)
        => new(AccountSubject.Read(context.User), packageId);

    private static IResult PackageResult(Result<ShowcasePackageOutput> result, HttpContext context)
        => result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
}
