using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Accounts.Contracts;
using InflueConnect.Api.ExceptionHandlers;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using InflueConnect.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;

namespace InflueConnect.Api.Authorization;

internal sealed class AccountGate(RequestDelegate next)
{
    internal const string SuspendedCode = "ACCOUNTS_ACCOUNT_SUSPENDED";
    internal const string TermsRequiredCode = "ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED";

    public async Task InvokeAsync(HttpContext context, IAccountsModuleContract accounts)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint is null || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
            || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var access = AccountSubject.TryRead(context.User, out var id)
            ? await accounts.GetAccessStateAsync(id, context.RequestAborted)
            : null;

        var error = access switch
        {
            null => Error.Unauthorized(ErrorCodeMetadata.For(context, "UNAUTHENTICATED"), "Authentication is required."),
            { Status: "suspended" } => Error.Forbidden(SuspendedCode,
                "Sua conta está suspensa. Fale com contato@influeconnect.com.br."),
            { SessionVersion: var version } when version != AccountSubject.ReadSessionVersion(context.User) =>
                Error.Unauthorized(ErrorCodeMetadata.For(context, "UNAUTHENTICATED"), "Authentication is required."),
            { TermsUpToDate: false } when endpoint.Metadata.GetMetadata<AllowOutdatedTermsAttribute>() is null =>
                Error.Forbidden(TermsRequiredCode, "Accept the current terms to continue."),
            _ => null
        };
        if (error is not null)
        {
            await Result.Failure(error).ToProblemResult(context).ExecuteAsync(context);
            return;
        }

        await next(context);
    }
}
