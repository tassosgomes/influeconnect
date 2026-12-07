extern alias WorkerHost;

using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.MessageHandlers;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Infra.Data.Identity;
using InflueConnect.Accounts.Infra.Email.Delivery;
using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Infra.Persistence.Outbox;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using InflueConnect.Tests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace InflueConnect.IntegrationTests.Worker;

public sealed class WorkerHostStartupTest
{
    private const string DummyConnectionString =
        "Host=127.0.0.1;Port=5432;Database=influeconnect_worker_boot_test;Username=test;Password=test";

    [Fact(DisplayName = nameof(StartsInFileModeWithAccountsEventsHandlersAndFileSender))]
    [Trait("Integration", "Worker - Startup")]
    public async Task StartsInFileModeWithAccountsEventsHandlersAndFileSender()
    {
        var outboxDir = Path.Combine(Path.GetTempPath(), $"influeconnect-worker-test-{Guid.CreateVersion7():N}");
        await using var factory = CreateWorkerFactory(new Dictionary<string, string?>
        {
            ["Email:Mode"] = "file",
            ["Email:From"] = "InflueConnect <dev@influeconnect.test>",
            ["Email:OutboxPath"] = outboxDir
        });

        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(content);
        json.RootElement.GetProperty("status").GetString().Should().Be("Healthy");

        var registry = factory.Services.GetRequiredService<IntegrationEventRegistry>();
        registry.Resolve(AccountCreated.Type).Should().Be(typeof(AccountCreated));
        registry.Resolve(EmailConfirmed.Type).Should().Be(typeof(EmailConfirmed));
        registry.Resolve(ExistingEmailRegistration.Type).Should().Be(typeof(ExistingEmailRegistration));
        registry.Resolve(PasswordResetRequested.Type).Should().Be(typeof(PasswordResetRequested));
        registry.Resolve(AccountSuspended.Type).Should().Be(typeof(AccountSuspended));
        registry.Resolve(AccountReactivated.Type).Should().Be(typeof(AccountReactivated));
        registry.Resolve(ShowcaseNetworkChanged.Type).Should().Be(typeof(ShowcaseNetworkChanged));

        await using var scope = factory.Services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        provider.GetRequiredService<IAccountEmailSender>().Should().BeOfType<FileAccountEmailSender>();
        provider.GetRequiredService<IIntegrationEventHandler<AccountCreated>>().Should().BeOfType<SendAccountConfirmation>();
        provider.GetRequiredService<IIntegrationEventHandler<ExistingEmailRegistration>>().Should().BeOfType<SendExistingEmailNotice>();
        provider.GetRequiredService<IIntegrationEventHandler<PasswordResetRequested>>().Should().BeOfType<SendPasswordReset>();
        provider.GetRequiredService<IIntegrationEventHandler<AccountSuspended>>().Should().BeOfType<SendAccountStatusNotice>();
        provider.GetRequiredService<IIntegrationEventHandler<AccountReactivated>>().Should().BeOfType<SendAccountStatusNotice>();
        provider.GetRequiredService<UserManager<AccountCredential>>().Should().NotBeNull();
    }

    [Fact(DisplayName = nameof(StartsInResendModeWithAccountsEventsHandlersAndResendSender))]
    [Trait("Integration", "Worker - Startup")]
    public async Task StartsInResendModeWithAccountsEventsHandlersAndResendSender()
    {
        await using var factory = CreateWorkerFactory(new Dictionary<string, string?>
        {
            ["Email:Mode"] = "resend",
            ["Email:From"] = "InflueConnect <no-reply@influeconnect.test>",
            ["Email:ResendApiKey"] = "re_test_key_123456"
        });

        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var registry = factory.Services.GetRequiredService<IntegrationEventRegistry>();
        registry.Resolve(AccountCreated.Type).Should().Be(typeof(AccountCreated));
        registry.Resolve(EmailConfirmed.Type).Should().Be(typeof(EmailConfirmed));
        registry.Resolve(ExistingEmailRegistration.Type).Should().Be(typeof(ExistingEmailRegistration));
        registry.Resolve(PasswordResetRequested.Type).Should().Be(typeof(PasswordResetRequested));

        await using var scope = factory.Services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        provider.GetRequiredService<IAccountEmailSender>().Should().BeOfType<ResendAccountEmailSender>();
        provider.GetRequiredService<IIntegrationEventHandler<AccountCreated>>().Should().BeOfType<SendAccountConfirmation>();
        provider.GetRequiredService<IIntegrationEventHandler<ExistingEmailRegistration>>().Should().BeOfType<SendExistingEmailNotice>();
        provider.GetRequiredService<IIntegrationEventHandler<PasswordResetRequested>>().Should().BeOfType<SendPasswordReset>();
    }

    [Fact(DisplayName = nameof(FailsValidateOnStartWhenResendApiKeyIsMissing))]
    [Trait("Integration", "Worker - Startup")]
    public async Task FailsValidateOnStartWhenResendApiKeyIsMissing()
    {
        await AssertStartupValidationFailsAsync(new Dictionary<string, string?>
        {
            ["Email:Mode"] = "resend",
            ["Email:From"] = "InflueConnect <no-reply@influeconnect.test>",
            ["Email:ResendApiKey"] = ""
        }, "Email:ResendApiKey");
    }

    [Fact(DisplayName = nameof(FailsValidateOnStartWhenEmailModeIsInvalid))]
    [Trait("Integration", "Worker - Startup")]
    public async Task FailsValidateOnStartWhenEmailModeIsInvalid()
    {
        await AssertStartupValidationFailsAsync(new Dictionary<string, string?>
        {
            ["Email:Mode"] = "smtp",
            ["Email:From"] = "InflueConnect <dev@influeconnect.test>"
        }, "Email:Mode");
    }

    [Fact(DisplayName = nameof(FailsValidateOnStartWhenStorageEndpointIsInvalid))]
    [Trait("Integration", "Worker - Startup")]
    public async Task FailsValidateOnStartWhenStorageEndpointIsInvalid()
    {
        await AssertStartupValidationFailsAsync(new Dictionary<string, string?>
        {
            ["Email:Mode"] = "file",
            ["Email:From"] = "InflueConnect <dev@influeconnect.test>",
            ["Storage:Endpoint"] = "not-an-origin"
        }, "Storage:Endpoint");
    }

    private static async Task AssertStartupValidationFailsAsync(
        IReadOnlyDictionary<string, string?> settings,
        string expectedMessage)
    {
        using var recorder = new StartupFailureRecorder();
        await using var factory = CreateWorkerFactory(settings)
            .WithWebHostBuilder(builder => builder.ConfigureServices(
                services => services.AddSingleton<ILoggerProvider>(recorder)));

        // Program disposes the failed host, so the client may see ObjectDisposedException instead of
        // the validation failure. The client must fail; the reason comes from the host itself.
        Action act = () => factory.CreateClient();
        act.Should().Throw<Exception>();
        recorder.Failures.OfType<OptionsValidationException>().Should().NotBeEmpty()
            .And.OnlyContain(failure => failure.Message.Contains(
                expectedMessage, StringComparison.Ordinal));
    }

    private static WebApplicationFactory<WorkerHost::Program> CreateWorkerFactory(
        IReadOnlyDictionary<string, string?> overrides)
        => new WebApplicationFactory<WorkerHost::Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("EndToEndTest");
                builder.UseTestStorage();
                builder.UseSetting("ConnectionStrings:DefaultConnection", DummyConnectionString);
                builder.UseSetting("Outbox:PollingIntervalSeconds", "3600");
                foreach (var (key, value) in overrides)
                {
                    builder.UseSetting(key, value);
                }
            });
}
