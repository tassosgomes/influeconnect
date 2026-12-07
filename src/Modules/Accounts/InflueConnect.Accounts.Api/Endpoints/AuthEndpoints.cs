using InflueConnect.Accounts.Api.ApiModels.Responses;
using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.UseCases.Accounts.EnrollMfa;
using InflueConnect.Accounts.Application.UseCases.Accounts.GoogleLogin;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Application.UseCases.Accounts.Logout;
using InflueConnect.Accounts.Application.UseCases.Accounts.RefreshSession;
using InflueConnect.Accounts.Application.UseCases.Accounts.RequestPasswordReset;
using InflueConnect.Accounts.Application.UseCases.Accounts.ResetPassword;
using InflueConnect.Accounts.Application.UseCases.Accounts.VerifyMfa;
using InflueConnect.Infra.Http.Authorization;
using InflueConnect.Infra.Http.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InflueConnect.Accounts.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/auth");
        auth.MapPost("/login", LoginAsync).WithName("login").AllowAnonymous()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces<LoginOutput>().ProducesValidationProblem()
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(429).ProducesProblem(500);
        auth.MapPost("/google-login", GoogleLoginAsync).WithName("googleLogin").AllowAnonymous()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces<LoginOutput>().ProducesValidationProblem()
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(422).ProducesProblem(429).ProducesProblem(500);
        auth.MapPost("/mfa/enroll", EnrollMfaAsync).WithName("enrollMfa").AllowAnonymous()
            .Produces<MfaEnrollmentOutput>().ProducesValidationProblem().ProducesProblem(422).ProducesProblem(500);
        auth.MapPost("/mfa/verify", VerifyMfaAsync).WithName("verifyMfa").AllowAnonymous()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces<SessionOutput>().ProducesValidationProblem()
            .ProducesProblem(401).ProducesProblem(422).ProducesProblem(429).ProducesProblem(500);
        auth.MapPost("/refresh", RefreshAsync).WithName("refreshSession").AllowAnonymous()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces<SessionOutput>().ProducesValidationProblem()
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(429).ProducesProblem(500);
        auth.MapPost("/password-reset-requests", RequestPasswordResetAsync).WithName("requestPasswordReset").AllowAnonymous()
            .RequireRateLimiting(AccountsTraffic.PublicIpPolicy)
            .Produces(202).ProducesValidationProblem().ProducesProblem(429).ProducesProblem(500);
        auth.MapPost("/password-resets", ResetPasswordAsync).WithName("resetPassword").AllowAnonymous()
            .Produces(204).ProducesValidationProblem().ProducesProblem(422).ProducesProblem(500);
        auth.MapPost("/logout", LogoutAsync).WithName("logout").RequireAuthorization()
            .WithMetadata(new AllowOutdatedTermsAttribute())
            .Produces(204).ProducesValidationProblem().ProducesProblem(401).ProducesProblem(403).ProducesProblem(500);
    }

    private static async Task<IResult> LoginAsync(LoginInput input, ILogin useCase, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await useCase.ExecuteAsync(input, context.RequestAborted);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
    }

    private static async Task<IResult> GoogleLoginAsync(GoogleLoginInput input, IGoogleLogin useCase, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await useCase.ExecuteAsync(input, context.RequestAborted);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
    }

    private static async Task<IResult> EnrollMfaAsync(EnrollMfaInput input, IEnrollMfa useCase, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await useCase.ExecuteAsync(input, context.RequestAborted);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
    }

    private static async Task<IResult> VerifyMfaAsync(VerifyMfaInput input, IVerifyMfa useCase, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await useCase.ExecuteAsync(input, context.RequestAborted);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
    }

    private static async Task<IResult> RefreshAsync(RefreshTokenInput input, IRefreshSession useCase, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        var result = await useCase.ExecuteAsync(input, context.RequestAborted);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemResult(context);
    }

    private static async Task<IResult> RequestPasswordResetAsync(
        RequestPasswordResetInput input, IRequestPasswordReset useCase, HttpContext context)
    {
        var result = await useCase.ExecuteAsync(input, context.RequestAborted);
        return result.IsSuccess ? TypedResults.StatusCode(StatusCodes.Status202Accepted) : result.ToProblemResult(context);
    }

    private static async Task<IResult> ResetPasswordAsync(
        ResetPasswordInput input, IResetPassword useCase, HttpContext context)
    {
        var result = await useCase.ExecuteAsync(input, context.RequestAborted);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemResult(context);
    }

    private static async Task<IResult> LogoutAsync(RefreshTokenInput input, ILogout useCase, HttpContext context)
    {
        var result = await useCase.ExecuteAsync(new(AccountSubject.Read(context.User), input), context.RequestAborted);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemResult(context);
    }
}
