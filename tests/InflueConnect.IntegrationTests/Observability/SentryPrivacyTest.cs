using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Infra.Observability.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Sentry;
using Sentry.AspNetCore;
using Xunit;

namespace InflueConnect.IntegrationTests.Observability;

public sealed class SentryPrivacyTest
{
    [Fact(DisplayName = nameof(EventOmitsSensitiveRequestHeadersRegardlessOfCase))]
    [Trait("Integration", "Observability - Privacy")]
    public async Task EventOmitsSensitiveRequestHeadersRegardlessOfCase()
    {
        var transport = new RecordingSentryTransport("event");
        await using var app = CreateHost(transport);
        var cancellationToken = TestContext.Current.CancellationToken;
        await app.StartAsync(cancellationToken);

        var hub = app.Services.GetRequiredService<IHub>();
        hub.CaptureEvent(new SentryEvent { Message = "Privacy test", Request = CreateRequest() });

        AssertHeaders(await transport.WaitForPayloadAsync(cancellationToken));
        await app.StopAsync(cancellationToken);
    }

    [Fact(DisplayName = nameof(TransactionOmitsSensitiveRequestHeadersRegardlessOfCase))]
    [Trait("Integration", "Observability - Privacy")]
    public async Task TransactionOmitsSensitiveRequestHeadersRegardlessOfCase()
    {
        var transport = new RecordingSentryTransport("transaction");
        await using var app = CreateHost(transport);
        var cancellationToken = TestContext.Current.CancellationToken;
        await app.StartAsync(cancellationToken);

        var hub = app.Services.GetRequiredService<IHub>();
        var transaction = hub.StartTransaction("privacy-test", "test");
        transaction.Request = CreateRequest();
        transaction.Finish();

        AssertHeaders(await transport.WaitForPayloadAsync(cancellationToken));
        await app.StopAsync(cancellationToken);
    }

    private static WebApplication CreateHost(RecordingSentryTransport transport)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["OpenTelemetry:ServiceName"] = "sentry-privacy-test";
        builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] = null;
        builder.Configuration["Sentry:Dsn"] = "https://public@example.invalid/1";
        builder.Configuration["Sentry:TracesSampleRate"] = "1";
        builder.WebHost.UseTestServer();
        builder.AddObservabilityConfiguration(typeof(SentryPrivacyTest).Assembly);
        builder.Services.PostConfigure<SentryAspNetCoreOptions>(options => options.Transport = transport);
        return builder.Build();
    }

    private static SentryRequest CreateRequest() => new()
    {
        Headers =
        {
            ["authorization"] = "Bearer test-token",
            ["COOKIE"] = "session=test-session",
            ["rEfErEr"] = "https://example.invalid/?token=test-referrer",
            ["X-Request-Id"] = "privacy-test"
        }
    };

    private static void AssertHeaders(JsonElement payload)
    {
        var headers = payload.GetProperty("request").GetProperty("headers").EnumerateObject();
        var header = headers.Should().ContainSingle().Subject;
        header.Name.Should().Be("X-Request-Id");
        header.Value.GetString().Should().Be("privacy-test");
    }
}
