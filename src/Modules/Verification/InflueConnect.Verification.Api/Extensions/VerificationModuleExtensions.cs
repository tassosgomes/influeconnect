using FluentValidation;
using InflueConnect.Verification.Application;
using InflueConnect.Verification.Domain.SeedWork;
using InflueConnect.Verification.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Verification.Api.Extensions;

public static class VerificationModuleExtensions
{
    public static IServiceCollection AddVerificationModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<VerificationDbContext>(
            configuration,
            VerificationDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IVerificationUnitOfWork, VerificationUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<VerificationApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<VerificationApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapVerificationModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
