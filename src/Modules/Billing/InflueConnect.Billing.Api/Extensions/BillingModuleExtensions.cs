using FluentValidation;
using InflueConnect.Billing.Application;
using InflueConnect.Billing.Domain.SeedWork;
using InflueConnect.Billing.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Billing.Api.Extensions;

public static class BillingModuleExtensions
{
    public static IServiceCollection AddBillingModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<BillingDbContext>(
            configuration,
            BillingDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IBillingUnitOfWork, BillingUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<BillingApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<BillingApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapBillingModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
