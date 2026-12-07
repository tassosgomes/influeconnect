using InflueConnect.Creators.Api.ApiModels.Requests;
using InflueConnect.Creators.Api.ApiModels.Responses;
using InflueConnect.Creators.Api.Authorization;
using InflueConnect.Creators.Application.UseCases.Showcases.ApplyShowcasePhoto;
using InflueConnect.Creators.Application.UseCases.Showcases.CreatePhotoUpload;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using InflueConnect.SharedKernel.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Creators.Api.Endpoints;

internal static class ShowcasePhotoEndpoints
{
    private const string ApplyPhotoRoute = "applyShowcasePhoto";

    public static void MapShowcasePhotoEndpoints(this IEndpointRouteBuilder endpoints, string creatorPolicy)
    {
        var routes = endpoints.MapGroup("/showcases/me").WithTags("Photo").RequireAuthorization(creatorPolicy);
        routes.MapPost("/photo-uploads", CreateAsync).WithName("createPhotoUpload")
            .RequireRateLimiting(CreatorsTraffic.PhotoUploadsPolicy)
            .Produces<PhotoUploadOutput>(201)
            .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404)
            .ProducesProblem(422).ProducesProblem(429).ProducesProblem(500);
        routes.MapPut("/photo", ApplyAsync).WithName(ApplyPhotoRoute)
            .RequireRateLimiting(CreatorsTraffic.PhotoApplicationsPolicy)
            .Produces<ShowcaseResponse>()
            .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404)
            .ProducesProblem(422).ProducesProblem(429).ProducesProblem(500);
    }

    private static async Task<IResult> CreateAsync(
        CreatePhotoUploadRequest request, HttpContext context, ICreatePhotoUpload useCase,
        CancellationToken cancellationToken)
    {
        if (request.ContentType is null || request.SizeInBytes < 1)
        {
            return BadRequest(context);
        }

        var result = await useCase.ExecuteAsync(
            new(AccountSubject.Read(context.User), request.ContentType, request.SizeInBytes), cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemResult(context);
        }

        context.Response.Headers.CacheControl = "private, no-store";
        return TypedResults.CreatedAtRoute(result.Value, ApplyPhotoRoute);
    }

    private static async Task<IResult> ApplyAsync(
        ApplyPhotoRequest request, HttpContext context, IApplyShowcasePhoto useCase,
        CancellationToken cancellationToken)
    {
        if (request.Crop is null || request.Crop.X < 0 || request.Crop.Y < 0 || request.Crop.Size < 1)
        {
            return BadRequest(context);
        }

        var result = await useCase.ExecuteAsync(new(AccountSubject.Read(context.User), request.UploadId,
            new(request.Crop.X, request.Crop.Y, request.Crop.Size)), cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemResult(context);
        }

        context.Response.Headers.CacheControl = "private, no-store";
        return TypedResults.Ok(ShowcaseResponse.FromOutput(result.Value));
    }

    private static IResult BadRequest(HttpContext context)
        => Result.Failure(Error.Validation("CREATORS_VALIDATION_ERROR", "The photo request is invalid."))
            .ToProblemResult(context);
}
