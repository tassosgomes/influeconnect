using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.EndToEndTests.Creators;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.AspNetCore.Hosting;
using InflueConnect.Tests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Trace;
using Testcontainers.PostgreSql;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

public sealed class RegistrationTestFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;
    internal RegistrationMailbox Mailbox { get; } = new();
    internal RegistrationClock Clock { get; } = new();
    internal GoogleTestTokenVerifier Google { get; } = new();
    internal ProfileTelemetryRecorder ProfileTelemetry { get; } = new();

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connection = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
        {
            _postgres = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("influeconnect_registration_test")
                .WithUsername("influeconnect")
                .WithPassword("influeconnect_test")
                .Build();
            await _postgres.StartAsync(cancellationToken);
            connection = _postgres.GetConnectionString();
        }

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("EndToEndTest");
                builder.UseTestStorage();
                builder.UseSetting("ConnectionStrings:DefaultConnection", connection);
                builder.UseSetting("Auth:Jwt:SigningKey", "test-only-signing-key-for-accounts-end-to-end");
                builder.UseSetting("Auth:PublicRequestsPerMinute", "1000");
                builder.ConfigureLogging(logging => logging
                    .AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Information)
                    .AddProvider(ProfileTelemetry.LoggerProvider));
                builder.ConfigureTestServices(services =>
                {
                    services.AddAccountsEmailDelivery(new ConfigurationBuilder().Build());
                    services.Replace(ServiceDescriptor.Singleton<IAccountEmailSender>(Mailbox));
                    services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
                    services.Replace(ServiceDescriptor.Singleton<IGoogleIdTokenVerifier>(Google));
                    services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(ProfileTelemetry.TraceProcessor));
                });
            });

        _factory.Services.GetRequiredService<IntegrationEventRegistry>().RegisterAccountsEvents();
        await using var scope = CreateScope();
        await scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Database.MigrateAsync(cancellationToken);
        await scope.ServiceProvider.GetRequiredService<CreatorsDbContext>().Database.MigrateAsync(cancellationToken);
        Client = _factory.CreateClient();
    }

    internal WebApplicationFactory<Program> WithRateLimit(int limit)
        => _factory!.WithWebHostBuilder(builder =>
            builder.UseSetting("Auth:PublicRequestsPerMinute", limit.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    internal WebApplicationFactory<Program> WithPhotoStorage(string endpoint, Action<IServiceCollection> configure)
        => _factory!.WithWebHostBuilder(builder =>
        {
            builder.UseTestStorage(endpoint);
            builder.ConfigureTestServices(configure);
        });

    internal AsyncServiceScope CreateScope() => _factory!.Services.CreateAsyncScope();

    internal async Task ResetAsync(CancellationToken cancellationToken)
    {
        await using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE accounts.accounts, accounts.outbox_messages, accounts.email_deliveries CASCADE",
            cancellationToken);
        Clock.Reset();
        Mailbox.Messages.Clear();
        Google.Tokens.Clear();
    }

    internal async Task DispatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = CreateScope();
        var processor = scope.ServiceProvider.GetServices<IModuleOutboxProcessor>()
            .Single(processor => processor.ModuleName == AccountsDbContext.SchemaName);
        await processor.ProcessBatchAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }
}
