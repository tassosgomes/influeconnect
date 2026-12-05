using InflueConnect.Infra.Persistence.Outbox;
using InflueConnect.Infra.Persistence.Persistence;
using InflueConnect.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InflueConnect.Infra.Persistence.Extensions;

public static class ModulePersistenceExtensions
{
    public const string DefaultConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddOutboxInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(OutboxOptions.SectionName);

        services.AddOptions<OutboxOptions>()
            .Configure(options =>
            {
                if (int.TryParse(section[nameof(OutboxOptions.PollingIntervalSeconds)], out var polling))
                {
                    options.PollingIntervalSeconds = polling;
                }

                if (int.TryParse(section[nameof(OutboxOptions.BatchSize)], out var batchSize))
                {
                    options.BatchSize = batchSize;
                }

                if (int.TryParse(section[nameof(OutboxOptions.MaxAttempts)], out var maxAttempts))
                {
                    options.MaxAttempts = maxAttempts;
                }

                if (int.TryParse(section[nameof(OutboxOptions.RetentionDays)], out var retentionDays))
                {
                    options.RetentionDays = retentionDays;
                }

                if (int.TryParse(section[nameof(OutboxOptions.StaleWarningMinutes)], out var staleMinutes))
                {
                    options.StaleWarningMinutes = staleMinutes;
                }
            })
            .Validate(
                o => o.PollingIntervalSeconds > 0
                    && o.BatchSize > 0
                    && o.MaxAttempts > 0
                    && o.RetentionDays > 0
                    && o.StaleWarningMinutes > 0,
                "Outbox numeric options must be greater than zero.")
            .ValidateOnStart();

        services.TryAddSingleton<IntegrationEventRegistry>();
        services.TryAddScoped<IIntegrationEventDispatcher, InProcessIntegrationEventDispatcher>();

        return services;
    }

    public static IServiceCollection AddModuleDbContext<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string schema,
        bool isDevelopment)
        where TDbContext : ModuleDbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);

        var connectionString = configuration.GetConnectionString(DefaultConnectionStringName);

        services.AddDbContext<TDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__ef_migrations_history", schema);
                npgsql.MigrationsAssembly(typeof(TDbContext).Assembly.FullName);
            });

            if (isDevelopment)
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        services.AddScoped<IModuleOutboxProcessor, ModuleOutboxProcessor<TDbContext>>();

        return services;
    }
}
