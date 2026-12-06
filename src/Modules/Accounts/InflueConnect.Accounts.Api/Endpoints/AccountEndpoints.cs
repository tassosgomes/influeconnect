using InflueConnect.Accounts.Api.ApiModels.Responses;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.UseCases.Accounts.ConfirmEmail;
using InflueConnect.Accounts.Application.UseCases.Accounts.RegisterAccount;
using InflueConnect.Accounts.Application.UseCases.Terms.GetCurrentTerms;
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
            .Produces(StatusCodes.Status202Accepted).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity).ProducesProblem(StatusCodes.Status500InternalServerError);
        accounts.MapPost("/email-confirmations", ConfirmEmailAsync).WithName("confirmEmail").AllowAnonymous()
            .Produces(StatusCodes.Status204NoContent).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity).ProducesProblem(StatusCodes.Status500InternalServerError);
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

    private static async Task<CurrentTermsResponse> GetCurrentTermsAsync(
        IGetCurrentTerms useCase,
        AccountWebLinks links,
        CancellationToken cancellationToken)
    {
        var terms = await useCase.ExecuteAsync(cancellationToken);
        return new(terms.Version, terms.PublishedAt, links.ToWebUri(terms.Path));
    }
}
