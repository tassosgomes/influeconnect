using System.Threading.RateLimiting;
using InflueConnect.Accounts.Api.ApiModels.Responses;
using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Api.ExceptionHandlers;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Api.Extensions;

internal static class RateLimitingExtensions
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddRateLimitingConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("Auth:PublicRequestsPerMinute", 60);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AccountsTraffic.PublicIpPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = Window }));
            options.OnRejected = async (rejected, _) =>
            {
                var context = rejected.HttpContext;
                var delay = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : Window;
                var error = Error.TooManyRequests(ErrorCodeMetadata.For(context, "TOO_MANY_ATTEMPTS"),
                    "Too many attempts. Try again later.", delay);
                await Result.Failure(error).ToProblemResult(context).ExecuteAsync(context);
            };
        });

        return services;
    }
}
