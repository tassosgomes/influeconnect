using FluentValidation;
using InflueConnect.Creators.Api.Endpoints;
using InflueConnect.Creators.Application;
using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Regions.ListStates;
using InflueConnect.Creators.Contracts;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.Creators.Infra.Data.Queries;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Creators.Api.Extensions;

public static class CreatorsModuleExtensions
{
    public static IServiceCollection AddCreatorsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<CreatorsDbContext>(
            configuration,
            CreatorsDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<ICreatorsUnitOfWork, CreatorsUnitOfWork>();
        services.AddScoped<IRegionQueries, RegionQueries>();
        services.AddScoped<ICreatorsModuleContract, RegionLabels>();
        services.AddScoped<IListStates, ListStates>();

        services.Scan(scan => scan
            .FromAssemblyOf<CreatorsApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<CreatorsApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapCreatorsModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapRegionEndpoints();
        return endpoints;
    }
}
