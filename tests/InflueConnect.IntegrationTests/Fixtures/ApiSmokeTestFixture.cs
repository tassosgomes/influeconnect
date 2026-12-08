using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Billing.Infra.Data.Persistence;
using InflueConnect.Connections.Infra.Data.Persistence;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.Discovery.Infra.Data.Persistence;
using InflueConnect.Engagements.Infra.Data.Persistence;
using InflueConnect.Escrow.Infra.Data.Persistence;
using InflueConnect.Reputation.Infra.Data.Persistence;
using InflueConnect.Verification.Infra.Data.Persistence;
using InflueConnect.Tests.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace InflueConnect.IntegrationTests.Fixtures;

public sealed class ApiSmokeTestFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _postgresContainer;
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var externalConnectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        string connectionString;

        if (!string.IsNullOrWhiteSpace(externalConnectionString))
        {
            connectionString = externalConnectionString;
        }
        else
        {
            _postgresContainer = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("influeconnect_test")
                .WithUsername("influeconnect")
                .WithPassword("influeconnect_test")
                .Build();

            await _postgresContainer.StartAsync();
            connectionString = _postgresContainer.GetConnectionString();
        }

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("EndToEndTest");
                builder.UseTestStorage();
                builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
                builder.UseSetting("Auth:Jwt:SigningKey", "test-only-signing-key-for-api-smoke-test");
            });

        await MigrateAllModulesAsync(_factory.Services);
        Client = _factory.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();

        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_postgresContainer is not null)
        {
            await _postgresContainer.DisposeAsync();
        }
    }

    private static async Task MigrateAllModulesAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        DbContext[] contexts =
        [
            provider.GetRequiredService<AccountsDbContext>(),
            provider.GetRequiredService<CreatorsDbContext>(),
            provider.GetRequiredService<VerificationDbContext>(),
            provider.GetRequiredService<DiscoveryDbContext>(),
            provider.GetRequiredService<ConnectionsDbContext>(),
            provider.GetRequiredService<EngagementsDbContext>(),
            provider.GetRequiredService<BillingDbContext>(),
            provider.GetRequiredService<ReputationDbContext>(),
            provider.GetRequiredService<EscrowDbContext>()
        ];

        foreach (var context in contexts)
        {
            await context.Database.MigrateAsync();
        }
    }
}
