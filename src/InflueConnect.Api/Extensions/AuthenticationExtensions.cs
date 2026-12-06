using InflueConnect.Accounts.Api.ApiModels.Responses;
using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Api.ExceptionHandlers;
using InflueConnect.SharedKernel.Results;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace InflueConnect.Api.Extensions;

internal static class AuthenticationExtensions
{
    public static IServiceCollection AddAuthenticationConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAccountsJwt(configuration);
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure(options =>
            {
                options.Events.OnChallenge = context =>
                {
                    context.HandleResponse();
                    context.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;
                    var error = Error.Unauthorized(ErrorCodeMetadata.For(context.HttpContext, "UNAUTHENTICATED"),
                        "Authentication is required.");
                    return Result.Failure(error).ToProblemResult(context.HttpContext).ExecuteAsync(context.HttpContext);
                };
                options.Events.OnForbidden = context =>
                {
                    var error = Error.Forbidden(ErrorCodeMetadata.For(context.HttpContext, "FORBIDDEN"),
                        "Access to this operation is forbidden.");
                    return Result.Failure(error).ToProblemResult(context.HttpContext).ExecuteAsync(context.HttpContext);
                };
            });

        return services;
    }
}
