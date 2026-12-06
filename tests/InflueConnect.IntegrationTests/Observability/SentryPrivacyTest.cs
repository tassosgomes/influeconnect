using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Infra.Observability.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Sentry;
using Sentry.AspNetCore;
using Xunit;

namespace InflueConnect.IntegrationTests.Observability;

public sealed class SentryPrivacyTest
{
    private const string ProxyIp = "192.0.2.1";
    private const string ClientIp = "198.51.100.42";
    private const string PriorHopIp = "203.0.113.9";
    private const string ClientIpv6 = "2001:db8::42";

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

        AssertSyntheticHeaders(await transport.WaitForPayloadAsync(cancellationToken));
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

        AssertSyntheticHeaders(await transport.WaitForPayloadAsync(cancellationToken));
        await app.StopAsync(cancellationToken);
    }

    [Fact(DisplayName = nameof(HttpRequestEventOmitsOriginAndSensitiveHeaders))]
    [Trait("Integration", "Observability - Privacy")]
    public async Task HttpRequestEventOmitsOriginAndSensitiveHeaders()
    {
        var transport = new RecordingSentryTransport("event");
        await using var app = CreateHttpHost(transport);
        var cancellationToken = TestContext.Current.CancellationToken;
        await app.StartAsync(cancellationToken);

        using var client = app.GetTestClient();
        using var request = CreateHttpRequest("/privacy-event");
        using var response = await client.SendAsync(request, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssertHttpPayload(await transport.WaitForPayloadAsync(cancellationToken));
        await app.StopAsync(cancellationToken);
    }

    [Fact(DisplayName = nameof(HttpRequestTransactionOmitsOriginAndSensitiveHeaders))]
    [Trait("Integration", "Observability - Privacy")]
    public async Task HttpRequestTransactionOmitsOriginAndSensitiveHeaders()
    {
        var transport = new RecordingSentryTransport("transaction");
        await using var app = CreateHttpHost(transport);
        var cancellationToken = TestContext.Current.CancellationToken;
        await app.StartAsync(cancellationToken);

        using var client = app.GetTestClient();
        using var request = CreateHttpRequest("/privacy-transaction");
        using var response = await client.SendAsync(request, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssertHttpPayload(await transport.WaitForPayloadAsync(cancellationToken));
        await app.StopAsync(cancellationToken);
    }

    private static WebApplication CreateHost(RecordingSentryTransport transport)
    {
        var builder = CreateBuilder(transport);
        return builder.Build();
    }

    private static WebApplication CreateHttpHost(RecordingSentryTransport transport)
    {
        var builder = CreateBuilder(transport);
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("192.0.2.0/24"));
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            options.ForwardLimit = 1;
        });

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(ProxyIp);
            await next();
        });
        app.UseForwardedHeaders();
        app.MapGet("/privacy-event", (HttpContext context, IHub hub) =>
        {
            context.Connection.RemoteIpAddress.Should().Be(IPAddress.Parse(ClientIp));
            context.Request.Headers.Should().ContainKey("X-Original-For");
            hub.CaptureMessage("Privacy HTTP event");
            return Results.Ok();
        });
        app.MapGet("/privacy-transaction", (HttpContext context, IHub hub) =>
        {
            context.Connection.RemoteIpAddress.Should().Be(IPAddress.Parse(ClientIp));
            context.Request.Headers.Should().ContainKey("X-Original-For");
            var transaction = hub.StartTransaction("privacy-http-transaction", "http.server");
            transaction.Finish();
            return Results.Ok();
        });
        return app;
    }

    private static WebApplicationBuilder CreateBuilder(RecordingSentryTransport transport)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["OpenTelemetry:ServiceName"] = "sentry-privacy-test";
        builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] = null;
        builder.Configuration["Sentry:Dsn"] = "https://public@example.invalid/1";
        builder.Configuration["Sentry:TracesSampleRate"] = "1";
        builder.WebHost.UseTestServer();
        builder.AddObservabilityConfiguration(typeof(SentryPrivacyTest).Assembly);
        builder.Services.PostConfigure<SentryAspNetCoreOptions>(options => options.Transport = transport);
        return builder;
    }

    private static SentryRequest CreateRequest() => new()
    {
        Headers =
        {
            ["authorization"] = "Bearer test-token",
            ["COOKIE"] = "session=test-session",
            ["rEfErEr"] = "https://example.invalid/?token=test-referrer",
            ["x-forwarded-for"] = $"{PriorHopIp}, {ClientIp}",
            ["X-REAL-IP"] = ClientIp,
            ["cf-connecting-ip"] = ClientIp,
            ["cF-cOnNeCtInG-iPv6"] = ClientIpv6,
            ["tRuE-cLiEnT-iP"] = ClientIp,
            ["x-client-ip"] = ClientIp,
            ["FORWARDED"] = $"for={ClientIp};proto=https",
            ["x-original-for"] = $"{ProxyIp}:0",
            ["X-Request-Id"] = "privacy-test"
        }
    };

    private static HttpRequestMessage CreateHttpRequest(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("authorization", "Bearer test-token");
        request.Headers.TryAddWithoutValidation("COOKIE", "session=test-session");
        request.Headers.TryAddWithoutValidation("rEfErEr", "https://example.invalid/?token=test-referrer");
        request.Headers.TryAddWithoutValidation("x-forwarded-for", $"{PriorHopIp}, {ClientIp}");
        request.Headers.TryAddWithoutValidation("X-REAL-IP", ClientIp);
        request.Headers.TryAddWithoutValidation("cf-connecting-ip", ClientIp);
        request.Headers.TryAddWithoutValidation("cF-cOnNeCtInG-iPv6", ClientIpv6);
        request.Headers.TryAddWithoutValidation("tRuE-cLiEnT-iP", ClientIp);
        request.Headers.TryAddWithoutValidation("x-client-ip", ClientIp);
        request.Headers.TryAddWithoutValidation("FORWARDED", $"for={ClientIp};proto=https");
        request.Headers.TryAddWithoutValidation("X-Request-Id", "privacy-test");
        return request;
    }

    private static void AssertSyntheticHeaders(JsonElement payload)
    {
        var headers = payload.GetProperty("request").GetProperty("headers").EnumerateObject();
        var header = headers.Should().ContainSingle().Subject;
        header.Name.Should().Be("X-Request-Id");
        header.Value.GetString().Should().Be("privacy-test");
        AssertNoSensitiveValues(payload);
    }

    private static void AssertHttpPayload(JsonElement payload)
    {
        var headers = payload.GetProperty("request").GetProperty("headers")
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString(), StringComparer.OrdinalIgnoreCase);

        headers.Should().ContainKey("X-Request-Id").WhoseValue.Should().Be("privacy-test");
        headers.Keys.Should().NotContain(
            header => header.Equals("Authorization", StringComparison.OrdinalIgnoreCase)
                || header.Equals("Cookie", StringComparison.OrdinalIgnoreCase)
                || header.Equals("Referer", StringComparison.OrdinalIgnoreCase)
                || header.Equals("X-Forwarded-For", StringComparison.OrdinalIgnoreCase)
                || header.Equals("X-Real-IP", StringComparison.OrdinalIgnoreCase)
                || header.Equals("CF-Connecting-IP", StringComparison.OrdinalIgnoreCase)
                || header.Equals("CF-Connecting-IPv6", StringComparison.OrdinalIgnoreCase)
                || header.Equals("True-Client-IP", StringComparison.OrdinalIgnoreCase)
                || header.Equals("X-Client-IP", StringComparison.OrdinalIgnoreCase)
                || header.Equals("Forwarded", StringComparison.OrdinalIgnoreCase)
                || header.Equals("X-Original-For", StringComparison.OrdinalIgnoreCase));

        AssertNoSensitiveValues(payload);
    }

    private static void AssertNoSensitiveValues(JsonElement payload)
    {
        var raw = payload.GetRawText();
        raw.Should().NotContain(ProxyIp);
        raw.Should().NotContain(ClientIp);
        raw.Should().NotContain(PriorHopIp);
        raw.Should().NotContain(ClientIpv6);
        raw.Should().NotContain("test-token");
        raw.Should().NotContain("test-session");
        raw.Should().NotContain("test-referrer");
    }
}
