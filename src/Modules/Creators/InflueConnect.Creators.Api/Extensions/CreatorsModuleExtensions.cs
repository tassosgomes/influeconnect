using FluentValidation;
using InflueConnect.Creators.Api.Endpoints;
using InflueConnect.Creators.Application;
using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Niches.ListCreatorNiches;
using InflueConnect.Creators.Application.UseCases.Regions.ListStates;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Contracts;
using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.Creators.Infra.Data.Queries;
using InflueConnect.Creators.Infra.Data.Repositories;
using InflueConnect.Creators.Infra.Photos;
using InflueConnect.Infra.Storage;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.Infra.Persistence.Outbox;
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

        // Showcase queries carry account identifiers and creator profile data.
        services.AddModuleDbContext<CreatorsDbContext>(
            configuration, CreatorsDbContext.SchemaName, isDevelopment: false);

        services.AddScoped<ICreatorsUnitOfWork, CreatorsUnitOfWork>();
        services.AddScoped<IShowcaseRepository, ShowcaseRepository>();
        services.AddScoped<IPhotoUploadRepository, PhotoUploadRepository>();
        services.AddObjectStorage(configuration);
        services.AddSingleton<IShowcasePhotoStorage, ShowcasePhotoStorage>();
        services.AddSingleton<IShowcasePhotoProcessor, ShowcasePhotoProcessor>();
        services.AddScoped<IRegionQueries, RegionQueries>();
        services.AddScoped<INicheQueries, NicheQueries>();
        services.AddScoped<ShowcaseOutputReader>();
        services.AddScoped<ShowcasePackageMutation>();
        services.AddScoped<ShowcasePublication>();
        services.AddScoped<ICreatorsModuleContract, RegionLabels>();
        services.AddScoped<IListStates, ListStates>();
        services.AddScoped<IListCreatorNiches, ListCreatorNiches>();

        services.Scan(scan => scan
            .FromAssemblyOf<CreatorsApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<CreatorsApplicationAssembly>();

        return services;
    }

    public static void RegisterCreatorsEvents(this IntegrationEventRegistry registry)
    {
        registry.Register<ShowcaseNetworkChanged>(ShowcaseNetworkChanged.Type);
        registry.Register<ShowcasePhotoReplaced>(ShowcasePhotoReplaced.Type);
        registry.Register<ShowcasePublished>(ShowcasePublished.Type);
        registry.Register<ShowcasePaused>(ShowcasePaused.Type);
        registry.Register<ShowcaseUpdated>(ShowcaseUpdated.Type);
    }

    public static IEndpointRouteBuilder MapCreatorsModule(this IEndpointRouteBuilder endpoints, string creatorPolicy)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapRegionEndpoints();
        endpoints.MapNicheEndpoints();
        endpoints.MapShowcaseEndpoints(creatorPolicy);
        endpoints.MapShowcaseMediaKitEndpoints(creatorPolicy);
        endpoints.MapShowcasePhotoEndpoints(creatorPolicy);
        endpoints.MapShowcasePackageEndpoints(creatorPolicy);
        return endpoints;
    }
}
