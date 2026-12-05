using FluentValidation;
using InflueConnect.Engagements.Application;
using InflueConnect.Engagements.Domain.SeedWork;
using InflueConnect.Engagements.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Engagements.Api.Extensions;

public static class EngagementsModuleExtensions
{
    public static IServiceCollection AddEngagementsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<EngagementsDbContext>(
            configuration,
            EngagementsDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IEngagementsUnitOfWork, EngagementsUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<EngagementsApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<EngagementsApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapEngagementsModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
