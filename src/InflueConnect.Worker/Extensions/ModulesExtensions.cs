using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Billing.Api.Extensions;
using InflueConnect.Connections.Api.Extensions;
using InflueConnect.Creators.Api.Extensions;
using InflueConnect.Discovery.Api.Extensions;
using InflueConnect.Engagements.Api.Extensions;
using InflueConnect.Escrow.Api.Extensions;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.Reputation.Api.Extensions;
using InflueConnect.Verification.Api.Extensions;

namespace InflueConnect.Worker.Extensions;

public static class ModulesExtensions
{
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
}
