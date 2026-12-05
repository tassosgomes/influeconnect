using FluentValidation;
using InflueConnect.Connections.Application;
using InflueConnect.Connections.Domain.SeedWork;
using InflueConnect.Connections.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Connections.Api.Extensions;

public static class ConnectionsModuleExtensions
{
    public static IServiceCollection AddConnectionsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<ConnectionsDbContext>(
            configuration,
            ConnectionsDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IConnectionsUnitOfWork, ConnectionsUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<ConnectionsApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<ConnectionsApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapConnectionsModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
