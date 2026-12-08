extern alias WorkerHost;

using System.Net;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.AspNetCore.Hosting;
using InflueConnect.Tests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace InflueConnect.IntegrationTests.Accounts;

public sealed class ResendOutboxTest
{
    [Fact(DisplayName = nameof(TimedOutEmailStaysPendingWhileTheNextEmailIsDelivered))]
    [Trait("Integration", "Accounts - Hardening Robustness")]
    public async Task TimedOutEmailStaysPendingWhileTheNextEmailIsDelivered()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var account = Account.RegisterWithGoogle(
            new("creator", "Test creator", "creator@example.test", "2026-12-01"), DateTimeOffset.UtcNow);
        var events = new[] { new ExistingEmailRegistration(account.Id), new ExistingEmailRegistration(account.Id) }
            .OrderBy(message => message.EventId).ToArray();
        var slow = events[0].EventId;
        var next = events[1].EventId;
        using var handler = new SlowResendHttpMessageHandler($"{slow:N}");
        await using var postgres = new PostgreSqlBuilder("postgres:18")
            .WithDatabase("resend_outbox_test")
            .WithUsername("influeconnect")
            .WithPassword("influeconnect_test")
            .Build();
        await postgres.StartAsync(cancellation);

        await using var worker = new WebApplicationFactory<WorkerHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("EndToEndTest");
            builder.UseTestStorage();
            builder.UseSetting("ConnectionStrings:DefaultConnection", postgres.GetConnectionString());
            builder.UseSetting("Outbox:PollingIntervalSeconds", "3600");
            builder.UseSetting("Email:Mode", "resend");
            builder.UseSetting("Email:From", "InflueConnect <test@influeconnect.test>");
            builder.UseSetting("Email:ResendApiKey", "re_test_outbox");
            builder.ConfigureTestServices(services => services.ConfigureHttpClientDefaults(http =>
                http.ConfigurePrimaryHttpMessageHandler(() => handler)));
        });

        using var client = worker.CreateClient();
        using var health = await client.GetAsync("/health/live", cancellation);
        health.StatusCode.Should().Be(HttpStatusCode.OK);
        await using (var scope = worker.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
            await db.Database.MigrateAsync(cancellation);
            db.Add(account);
            db.OutboxMessages.AddRange(events.Select(message => OutboxMessage.Create(message.EventId,
                message.EventType, JsonSerializer.Serialize(message, JsonSerializerOptions.Web), message.OccurredOn, null)));
            await db.SaveChangesAsync(cancellation);
        }

        (await DispatchAsync(worker.Services, cancellation)).Should().Be(1);
        await using (var scope = worker.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
            var messages = await db.OutboxMessages.ToDictionaryAsync(message => message.Id, cancellation);
            messages[slow].ProcessedOn.Should().BeNull();
            messages[slow].Attempts.Should().Be(1);
            messages[slow].LastError.Should().Be("InvalidOperationException: The email provider rejected the message.");
            messages[next].ProcessedOn.Should().NotBeNull();
        }
        handler.CancelledAttempts.Should().BeInRange(2, 4);
        handler.IdempotencyKeys.Should().Equal(Enumerable.Repeat($"{slow:N}", handler.CancelledAttempts)
            .Append($"{next:N}"));

        handler.DelaySlowEmail = false;
        (await DispatchAsync(worker.Services, cancellation)).Should().Be(1);
        handler.IdempotencyKeys.Last().Should().Be($"{slow:N}");
        await using var finalScope = worker.Services.CreateAsyncScope();
        var finalDb = finalScope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var recovered = await finalDb.OutboxMessages.SingleAsync(message => message.Id == slow, cancellation);
        recovered.ProcessedOn.Should().NotBeNull();
        recovered.LastError.Should().BeNull();
    }

    private static async Task<int> DispatchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetServices<IModuleOutboxProcessor>()
            .Single(processor => processor.ModuleName == AccountsDbContext.SchemaName);
        return await processor.ProcessBatchAsync(cancellationToken);
    }

    private sealed class SlowResendHttpMessageHandler(string slowKey) : HttpMessageHandler
    {
        public List<string> IdempotencyKeys { get; } = [];
        public int CancelledAttempts { get; private set; }
        public bool DelaySlowEmail { get; set; } = true;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var key = request.Headers.GetValues("Idempotency-Key").Single();
            IdempotencyKeys.Add(key);
            if (DelaySlowEmail && key == slowKey)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(40), cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    CancelledAttempts++;
                    throw;
                }
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"id":"00000000-0000-0000-0000-000000000001"}""",
                    Encoding.UTF8, "application/json")
            };
        }
    }
}
