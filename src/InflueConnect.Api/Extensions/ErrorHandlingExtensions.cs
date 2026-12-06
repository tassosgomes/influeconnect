using System.Diagnostics;
using InflueConnect.Api.ExceptionHandlers;

namespace InflueConnect.Api.Extensions;

public static class ErrorHandlingExtensions
{
    public static IServiceCollection AddErrorHandlingConfiguration(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;

                if (!context.ProblemDetails.Extensions.ContainsKey("traceId"))
                {
                    context.ProblemDetails.Extensions["traceId"] =
                        Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
                }

                var code = (context.ProblemDetails.Extensions.TryGetValue("code", out var value) ? value as string : null)
                    ?? context.ProblemDetails.Status switch
                    {
                        StatusCodes.Status400BadRequest => "VALIDATION_ERROR",
                        StatusCodes.Status401Unauthorized => "UNAUTHENTICATED",
                        StatusCodes.Status403Forbidden => "FORBIDDEN",
                        _ => "INTERNAL_ERROR"
                    };
                context.ProblemDetails.Extensions["code"] = ErrorCodeMetadata.For(context.HttpContext, code);
            };
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}
