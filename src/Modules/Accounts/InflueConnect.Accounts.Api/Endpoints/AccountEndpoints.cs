using InflueConnect.Accounts.Api.ApiModels.Responses;
using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Accounts.Application.UseCases.Accounts.GetCurrentAccount;
using InflueConnect.Accounts.Application.UseCases.Accounts.ResendEmailConfirmation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.UseCases.Accounts.AcceptTerms;
using InflueConnect.Accounts.Application.UseCases.Accounts.ConfirmEmail;
using InflueConnect.Accounts.Application.UseCases.Accounts.RegisterAccount;
using InflueConnect.Accounts.Application.UseCases.Terms.GetCurrentTerms;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Accounts.Api.Endpoints;

internal static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var accounts = endpoints.MapGroup("/accounts");
        accounts.MapPost("", RegisterAccountAsync).WithName("registerAccount").AllowAnonymous()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces(StatusCodes.Status202Accepted).ProducesValidationProblem().ProducesProblem(429)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity).ProducesProblem(StatusCodes.Status500InternalServerError);
        accounts.MapPost("/email-confirmations", ConfirmEmailAsync).WithName("confirmEmail").AllowAnonymous()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(429)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity).ProducesProblem(StatusCodes.Status500InternalServerError);
        accounts.MapGet("/me", GetCurrentAccountAsync).WithName("getCurrentAccount").RequireAuthorization()
            .WithMetadata(new AllowOutdatedTermsAttribute())
            .Produces<CurrentAccountOutput>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(500);
        accounts.MapPost("/me/terms-acceptances", AcceptTermsAsync).WithName("acceptTerms").RequireAuthorization()
            .WithMetadata(new AllowOutdatedTermsAttribute())
            .Produces(204).ProducesValidationProblem().ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(422).ProducesProblem(500);
        accounts.MapPost("/me/email-confirmation-requests", ResendEmailConfirmationAsync)
            .WithName("resendEmailConfirmation").RequireAuthorization()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces(202).ProducesProblem(401).ProducesProblem(403).ProducesProblem(429).ProducesProblem(500);
        endpoints.MapGet("/terms/current", GetCurrentTermsAsync).WithName("getCurrentTerms").AllowAnonymous()
            .Produces<CurrentTermsResponse>().ProducesProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> RegisterAccountAsync(
        RegisterAccountInput input,
        IRegisterAccount useCase,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(input, cancellationToken);
        return result.IsSuccess ? TypedResults.StatusCode(StatusCodes.Status202Accepted) : result.ToProblemResult(httpContext);
    }

    private static async Task<IResult> ConfirmEmailAsync(
        ConfirmEmailInput input,
        IConfirmEmail useCase,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(input, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemResult(httpContext);
    }

    private static async Task<IResult> GetCurrentAccountAsync(IGetCurrentAccount useCase, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await useCase.ExecuteAsync(AccountSubject.Read(context.User), context.RequestAborted);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
    }

    private static async Task<IResult> AcceptTermsAsync(
        AcceptTermsRequest request, IAcceptTerms useCase, HttpContext context)
    {
        var result = await useCase.ExecuteAsync(new(AccountSubject.Read(context.User), request), context.RequestAborted);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemResult(context);
    }

    private static async Task<IResult> ResendEmailConfirmationAsync(IResendEmailConfirmation useCase, HttpContext context)
    {
        await useCase.ExecuteAsync(AccountSubject.Read(context.User), context.RequestAborted);
        return TypedResults.StatusCode(StatusCodes.Status202Accepted);
    }

    private static async Task<CurrentTermsResponse> GetCurrentTermsAsync(
        IGetCurrentTerms useCase,
        AccountWebLinks links,
        CancellationToken cancellationToken)
    {
        var terms = await useCase.ExecuteAsync(cancellationToken);
        return new(terms.Version, terms.PublishedAt, links.ToWebUri(terms.Path));
    }
}
