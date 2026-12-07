using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Api.Authorization;
using InflueConnect.Api.ExceptionHandlers;
using InflueConnect.Billing.Api.Extensions;
using InflueConnect.Connections.Api.Extensions;
using InflueConnect.Creators.Api.Extensions;
using InflueConnect.Discovery.Api.Extensions;
using InflueConnect.Engagements.Api.Extensions;
using InflueConnect.Escrow.Api.Extensions;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.Reputation.Api.Extensions;
using InflueConnect.Verification.Api.Extensions;

namespace InflueConnect.Api.Extensions;

public static class ModulesExtensions
{
    public const string ApiVersionPrefix = "/api/v1";

    public static IServiceCollection AddModulesConfiguration(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddOutboxInfrastructure(configuration);

        services
            .AddAccountsModule(configuration, environment)
            .AddCreatorsModule(configuration, environment)
            .AddVerificationModule(configuration, environment)
            .AddDiscoveryModule(configuration, environment)
            .AddConnectionsModule(configuration, environment)
            .AddEngagementsModule(configuration, environment)
            .AddBillingModule(configuration, environment)
            .AddReputationModule(configuration, environment)
            .AddEscrowModule(configuration, environment);

        return services;
    }

    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var v1 = endpoints.MapGroup(ApiVersionPrefix).RequireAuthorization();

        v1.MapGroup("").WithMetadata(new ErrorCodeMetadata("ACCOUNTS")).MapAccountsModule(Policies.RequireAdmin);

        v1.MapGroup("").WithMetadata(new ErrorCodeMetadata("CREATORS")).MapCreatorsModule(Policies.RequireCreator);

        v1.MapVerificationModule()
            .MapDiscoveryModule()
            .MapConnectionsModule()
            .MapEngagementsModule()
            .MapBillingModule()
            .MapReputationModule()
            .MapEscrowModule();

        return endpoints;
    }
}
