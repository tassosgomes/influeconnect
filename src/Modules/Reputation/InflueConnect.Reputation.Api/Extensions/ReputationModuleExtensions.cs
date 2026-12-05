using FluentValidation;
using InflueConnect.Reputation.Application;
using InflueConnect.Reputation.Domain.SeedWork;
using InflueConnect.Reputation.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Reputation.Api.Extensions;

public static class ReputationModuleExtensions
{
    public static IServiceCollection AddReputationModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<ReputationDbContext>(
            configuration,
            ReputationDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IReputationUnitOfWork, ReputationUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<ReputationApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<ReputationApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapReputationModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
