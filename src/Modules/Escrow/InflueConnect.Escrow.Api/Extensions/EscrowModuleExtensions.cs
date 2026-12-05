using FluentValidation;
using InflueConnect.Escrow.Application;
using InflueConnect.Escrow.Domain.SeedWork;
using InflueConnect.Escrow.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Escrow.Api.Extensions;

public static class EscrowModuleExtensions
{
    public static IServiceCollection AddEscrowModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<EscrowDbContext>(
            configuration,
            EscrowDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IEscrowUnitOfWork, EscrowUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<EscrowApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<EscrowApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapEscrowModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
