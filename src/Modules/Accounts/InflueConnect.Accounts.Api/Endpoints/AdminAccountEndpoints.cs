using InflueConnect.Accounts.Api.ApiModels;
using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Common;
using InflueConnect.Accounts.Application.UseCases.Accounts.GetAccountAdmin;
using InflueConnect.Accounts.Application.UseCases.Accounts.ListAccountsAdmin;
using InflueConnect.Accounts.Application.UseCases.Accounts.ReactivateAccount;
using InflueConnect.Accounts.Application.UseCases.Accounts.SuspendAccount;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Accounts.Api.Endpoints;

internal static class AdminAccountEndpoints
{
    public static void MapAdminAccountEndpoints(this IEndpointRouteBuilder admin)
    {
        var accounts = admin.MapGroup("/accounts").AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        accounts.MapGet("", ListAccountsAsync).WithName("listAccountsAdmin").WithTags("Admin")
            .Produces<AdminAccountPage>().ProducesValidationProblem().ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(500);
        accounts.MapGet("/{accountId:guid}", GetAccountAsync).WithName("getAccountAdmin").WithTags("Admin")
            .Produces<AdminAccountDetail>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404)
            .ProducesProblem(500);
        accounts.MapPost("/{accountId:guid}/suspend", SuspendAccountAsync).WithName("suspendAccount").WithTags("Admin")
            .Produces<AdminAccountDetail>().ProducesValidationProblem().ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(404).ProducesProblem(422).ProducesProblem(500);
        accounts.MapPost("/{accountId:guid}/reactivate", ReactivateAccountAsync)
            .WithName("reactivateAccount").WithTags("Admin")
            .Produces<AdminAccountDetail>().ProducesValidationProblem().ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(404).ProducesProblem(422).ProducesProblem(500);
    }

    private static Task<AdminAccountPage> ListAccountsAsync(
        [AsParameters] AdminAccountQuery query, IListAccountsAdmin useCase, CancellationToken cancellationToken)
        => useCase.ExecuteAsync(new(query.Page ?? 1, query.Size ?? 10, query.Role, query.Status, query.Email),
            cancellationToken);

    private static Task<AdminAccountDetail> GetAccountAsync(
        Guid accountId, IGetAccountAdmin useCase, CancellationToken cancellationToken)
        => useCase.ExecuteAsync(accountId, cancellationToken);

    private static Task<AdminAccountDetail> SuspendAccountAsync(
        Guid accountId, AdminActionRequest request, ISuspendAccount useCase, HttpContext context)
        => useCase.ExecuteAsync(new(accountId, AccountSubject.Read(context.User), request), context.RequestAborted);

    private static Task<AdminAccountDetail> ReactivateAccountAsync(
        Guid accountId, AdminActionRequest request, IReactivateAccount useCase, HttpContext context)
        => useCase.ExecuteAsync(new(accountId, AccountSubject.Read(context.User), request), context.RequestAborted);
}
