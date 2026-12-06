using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - Hardening Origin")]
public sealed class HardeningOriginTest(RegistrationTestFixture fixture)
{
    private const string ForwardedFor = "X-Forwarded-For";
    private const string LoginPath = "/api/v1/auth/login";
    private const string ResendPath = "/api/v1/accounts/me/email-confirmation-requests";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact(DisplayName = nameof(SeparatesOriginsBehindATrustedProxy))]
    public async Task SeparatesOriginsBehindATrustedProxy()
    {
        await using var limited = fixture.WithRateLimit(1);
        await using var host = limited.WithWebHostBuilder(builder =>
            builder.UseSetting("Network:TrustedProxies", "192.0.2.0/24, 2001:db8:1::/48"));
        using var client = CreateClient(host.Server, IPAddress.Parse("::ffff:192.0.2.1"));

        // These fixtures also distinguish the rightmost hop from a second trusted hop.
        const string firstOrigin = "198.51.100.10, 192.0.2.10";
        const string secondOrigin = "198.51.100.10, 192.0.2.11";
        using var first = await LoginAsync(client, firstOrigin);
        first.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var limitedFirst = await LoginAsync(client, firstOrigin);
        await AssertRateLimitedAsync(limitedFirst);

        using var second = await LoginAsync(client, secondOrigin);
        second.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var directClient = CreateClient(host.Server, IPAddress.Parse("203.0.113.1"));
        using var direct = await LoginAsync(directClient, firstOrigin);
        direct.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var directRejected = await LoginAsync(directClient, secondOrigin);
        await AssertRateLimitedAsync(directRejected);
    }

    [Fact(DisplayName = nameof(IgnoresForwardedOriginsWithoutATrustedProxy))]
    public async Task IgnoresForwardedOriginsWithoutATrustedProxy()
    {
        await using var host = fixture.WithRateLimit(1);
        using var client = CreateClient(host.Server, IPAddress.Loopback);

        using var first = await LoginAsync(client, "198.51.100.10");
        first.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var next = await LoginAsync(client, "198.51.100.11");
        await AssertRateLimitedAsync(next);
    }

    [Fact(DisplayName = nameof(RejectsAboveTheLimitBeforeLookingUpAnAuthenticatedAccount))]
    public async Task RejectsAboveTheLimitBeforeLookingUpAnAuthenticatedAccount()
    {
        var accountId = Guid.CreateVersion7();
        var accounts = new AccountAccessProbe();

        await using var limited = fixture.WithRateLimit(1);
        await using var host = limited.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IAccountsModuleContract>(accounts))));
        await using var scope = host.Services.CreateAsyncScope();
        var issuer = scope.ServiceProvider.GetRequiredService<IAccessTokenIssuer>();
        var token = issuer.Issue(accountId, "creator", fixture.Clock.GetUtcNow().AddMinutes(5), sessionVersion: null);
        using var client = CreateClient(host.Server, IPAddress.Parse("203.0.113.10"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var first = await client.PostAsync(ResendPath, null, Cancellation);
        first.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        accounts.Lookups.Should().Equal(accountId);

        using var rejected = await client.PostAsync(ResendPath, null, Cancellation);
        await AssertRateLimitedAsync(rejected);
        accounts.Lookups.Should().Equal(accountId);
    }

    private static HttpClient CreateClient(TestServer server, IPAddress peer)
        => new(server.CreateHandler(context => context.Connection.RemoteIpAddress = peer))
        {
            BaseAddress = server.BaseAddress
        };

    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, LoginPath)
        {
            Content = JsonContent.Create(new { email = $"{Guid.CreateVersion7():N}@example.com", password = "test-password" })
        };
        request.Headers.Add(ForwardedFor, forwardedFor);
        return await client.SendAsync(request, Cancellation);
    }

    private static async Task AssertRateLimitedAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter?.Delta.Should().BeGreaterThan(TimeSpan.Zero);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        problem.GetProperty("code").GetString().Should().Be("ACCOUNTS_TOO_MANY_ATTEMPTS");
    }
}
