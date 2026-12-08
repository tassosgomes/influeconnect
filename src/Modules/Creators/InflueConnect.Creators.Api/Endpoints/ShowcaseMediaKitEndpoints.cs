using InflueConnect.Creators.Api.ApiModels.Requests;
using InflueConnect.Creators.Api.ApiModels.Responses;
using InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseMediaKit;
using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Creators.Api.Endpoints;

internal static class ShowcaseMediaKitEndpoints
{
    public static void MapShowcaseMediaKitEndpoints(this IEndpointRouteBuilder endpoints, string creatorPolicy)
    {
        endpoints.MapPut("/showcases/me/media-kit", SaveMediaKitAsync).WithName("saveShowcaseMediaKit")
            .WithTags("Showcase").RequireAuthorization(creatorPolicy)
            .Produces<ShowcaseResponse>()
            .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404)
            .ProducesProblem(422).ProducesProblem(500);
    }

    private static async Task<IResult> SaveMediaKitAsync(
        ShowcaseMediaKitRequest request, HttpContext context, ISaveShowcaseMediaKit useCase,
        CancellationToken cancellationToken)
    {
        var works = request.Works?.Select(work =>
            work is null ? null : new ShowcaseWorkInput(work.Title, work.Url)).ToArray();
        var audience = request.Audience is { } value
            ? new ShowcaseAudience(value.AgeRanges, value.PredominantGender, value.MunicipalityCodes) : null;
        var result = await useCase.ExecuteAsync(new(AccountSubject.Read(context.User), works, audience), cancellationToken);
        context.Response.Headers.CacheControl = "private, no-store";
        return result.IsSuccess
            ? TypedResults.Ok(ShowcaseResponse.FromOutput(result.Value))
            : result.ToProblemResult(context);
    }
}
