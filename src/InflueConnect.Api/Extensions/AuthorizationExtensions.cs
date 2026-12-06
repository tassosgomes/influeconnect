using InflueConnect.Api.Authorization;

namespace InflueConnect.Api.Extensions;

internal static class AuthorizationExtensions
{
    public static IServiceCollection AddAuthorizationConfiguration(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.RequireAdvertiser, policy => policy.RequireRole(Roles.Advertiser))
            .AddPolicy(Policies.RequireCreator, policy => policy.RequireRole(Roles.Creator))
            .AddPolicy(Policies.RequireAdmin, policy => policy.RequireRole(Roles.Admin));

        return services;
    }
}
