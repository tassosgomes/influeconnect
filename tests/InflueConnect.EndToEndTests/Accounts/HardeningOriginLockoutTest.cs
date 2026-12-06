using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - Hardening Origin Lockout")]
public sealed class HardeningOriginLockoutTest(RegistrationTestFixture fixture)
{
    private const string ForwardedFor = "X-Forwarded-For";
    private const string LoginPath = "/api/v1/auth/login";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact(DisplayName = nameof(LocksOnlyTheOriginThatFailedForTheSameEmail))]
    public async Task LocksOnlyTheOriginThatFailedForTheSameEmail()
    {
        await using var host = TrustedProxyHost();
        using var client = CreateClient(host.Server);
        var email = $"{Guid.CreateVersion7():N}@example.com";

        await FailFiveTimesAsync(client, email, "198.51.100.10");

        using var blocked = await LoginAsync(client, email, "198.51.100.10");
        await ExpectProblemAsync(blocked, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");
        blocked.Headers.RetryAfter?.Delta.Should().Be(TimeSpan.FromMinutes(15));

        using var otherOrigin = await LoginAsync(client, email, "198.51.100.11");
        await ExpectProblemAsync(otherOrigin, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
    }

    [Fact(DisplayName = nameof(PasswordResetClearsTheLockForEveryOrigin))]
    public async Task PasswordResetClearsTheLockForEveryOrigin()
    {
        await using var host = TrustedProxyHost();
        using var client = CreateClient(host.Server);
        var email = $"{Guid.CreateVersion7():N}@example.com";
        await FailFiveTimesAsync(client, email, "198.51.100.10");
        await FailFiveTimesAsync(client, email, "198.51.100.11");

        host.Services.GetRequiredService<ILoginAttempts>().Clear(email);

        foreach (var origin in new[] { "198.51.100.10", "198.51.100.11" })
        {
            using var response = await LoginAsync(client, email, origin);
            await ExpectProblemAsync(response, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        }
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> TrustedProxyHost()
        => fixture.WithRateLimit(1000).WithWebHostBuilder(builder =>
            builder.UseSetting("Network:TrustedProxies", "192.0.2.0/24"));

    private static HttpClient CreateClient(TestServer server)
        => new(server.CreateHandler(context => context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.1")))
        {
            BaseAddress = server.BaseAddress
        };

    private static async Task FailFiveTimesAsync(HttpClient client, string email, string origin)
    {
        for (var failure = 0; failure < 5; failure++)
        {
            using var denied = await LoginAsync(client, email, origin);
            await ExpectProblemAsync(denied, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        }
    }

    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, LoginPath)
        {
            Content = JsonContent.Create(new { email, password = "test-password" })
        };
        request.Headers.Add(ForwardedFor, origin);
        return await client.SendAsync(request, Cancellation);
    }

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        problem.GetProperty("code").GetString().Should().Be(code);
    }
}
