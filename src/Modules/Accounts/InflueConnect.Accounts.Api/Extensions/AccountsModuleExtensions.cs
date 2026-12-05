using FluentValidation;
using InflueConnect.Accounts.Application;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Accounts.Api.Extensions;

public static class AccountsModuleExtensions
{
    public static IServiceCollection AddAccountsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddModuleDbContext<AccountsDbContext>(
            configuration,
            AccountsDbContext.SchemaName,
            environment.IsDevelopment());

        services.AddScoped<IAccountsUnitOfWork, AccountsUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<AccountsApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<AccountsApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapAccountsModule(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints;
    }
}
