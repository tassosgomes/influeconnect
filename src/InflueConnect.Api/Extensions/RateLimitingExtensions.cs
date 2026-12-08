using System.Threading.RateLimiting;
using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Api.ExceptionHandlers;
using InflueConnect.Creators.Api.Authorization;
using InflueConnect.Infra.Http.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using InflueConnect.Infra.Http.Responses;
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
                    AccountsTraffic.OriginOf(context.Connection),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = Window }));
            options.AddPolicy(CreatorsTraffic.PhotoUploadsPolicy, PerAccountPhotoLimiter);
            options.AddPolicy(CreatorsTraffic.PhotoApplicationsPolicy, PerAccountPhotoLimiter);
            options.OnRejected = async (rejected, _) =>
            {
                var context = rejected.HttpContext;
                var delay = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : Window;
                var policy = context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
                var code = policy is CreatorsTraffic.PhotoUploadsPolicy or CreatorsTraffic.PhotoApplicationsPolicy
                    ? "TOO_MANY_REQUESTS"
                    : "TOO_MANY_ATTEMPTS";
                var error = Error.TooManyRequests(ErrorCodeMetadata.For(context, code),
                    "Too many attempts. Try again later.", delay);
                await Result.Failure(error).ToProblemResult(context).ExecuteAsync(context);
            };
        });

        return services;
    }

    private static RateLimitPartition<Guid> PerAccountPhotoLimiter(HttpContext context) =>
        RateLimitPartition.GetSlidingWindowLimiter(
            AccountSubject.Read(context.User),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = Window,
                SegmentsPerWindow = 60
            });
}
