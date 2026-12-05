using FluentValidation;
using InflueConnect.Discovery.Application;
using InflueConnect.Discovery.Domain.SeedWork;
using InflueConnect.Discovery.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Discovery.Api.Extensions;

public static class DiscoveryModuleExtensions
{
    public static IServiceCollection AddDiscoveryModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<DiscoveryDbContext>(
            configuration,
            DiscoveryDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IDiscoveryUnitOfWork, DiscoveryUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<DiscoveryApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<DiscoveryApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapDiscoveryModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
