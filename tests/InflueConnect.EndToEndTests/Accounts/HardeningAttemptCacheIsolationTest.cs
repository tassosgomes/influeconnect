using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.EnrollMfa;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - Hardening Access")]
public sealed class HardeningAttemptCacheIsolationTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string Auth = "/api/v1/auth";
    private const string ForwardedFor = "X-Forwarded-For";
    private const string AdminEmail = "admin-cache-isolation@example.test";
    private const string VictimEmail = "victim-cache-isolation@example.test";
    private const string TestPassword = "admin-test-only-password";
    private const int LoginSaturationEntries = 10_050;
    private const int MfaSaturationEntries = 1_050;
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = nameof(SaturatingPublicLoginCacheDoesNotBypassAdminMfaLockoutOrDropLoginClear))]
    public async Task SaturatingPublicLoginCacheDoesNotBypassAdminMfaLockoutOrDropLoginClear()
    {
        await using var host = TrustedProxyHost();
        using var client = CreateClient(host.Server);
        var secret = await EnableMfaAsync(host.Services, client);

        const string victimOrigin = "198.51.100.10";
        await FailLoginFiveTimesAsync(client, VictimEmail, victimOrigin);
        using var lockedBeforeSaturation = await PostLoginAsync(client, VictimEmail, "wrong-password", victimOrigin);
        await ExpectTooManyAttemptsAsync(lockedBeforeSaturation, TimeSpan.FromMinutes(15));

        var loginAttempts = host.Services.GetRequiredService<ILoginAttempts>();
        SaturateLoginCache(loginAttempts);

        // Confirm the public login cache genuinely hit its SizeLimit before asserting isolation.
        const string overflowEmail = "overflow-login@example.test";
        for (var attempt = 0; attempt < 5; attempt++)
        {
            loginAttempts.Complete(overflowEmail, "198.51.100.99", validCredentials: false);
        }

        loginAttempts.GetBlock(overflowEmail, "198.51.100.99").Should().BeNull();

        loginAttempts.Clear(VictimEmail);
        using var unlockedAfterClear = await PostLoginAsync(client, VictimEmail, "wrong-password", victimOrigin);
        await ExpectProblemAsync(unlockedAfterClear, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");

        await FailMfaCodesAsync(client, await LoginAdminAsync(client), secret, 4);
        await FailMfaCodesAsync(client, await LoginAdminAsync(client), secret, 4);
        var latest = await LoginAdminAsync(client);
        await FailMfaCodesAsync(client, latest, secret, 2);

        using var eleventh = await VerifyAsync(client, latest, WrongCode(secret));
        await ExpectTooManyAttemptsAsync(eleventh, TimeSpan.FromMinutes(15));
        using var blockedLogin = await PostLoginAsync(client, AdminEmail, TestPassword, "198.51.100.20");
        await ExpectTooManyAttemptsAsync(blockedLogin, TimeSpan.FromMinutes(15));
    }

    [Fact(DisplayName = nameof(MfaAttemptsUsesItsOwnBoundedCacheIndependentOfLoginAttempts))]
    public async Task MfaAttemptsUsesItsOwnBoundedCacheIndependentOfLoginAttempts()
    {
        await using var host = TrustedProxyHost();
        var mfaAttempts = host.Services.GetRequiredService<IMfaAttempts>();
        var loginAttempts = host.Services.GetRequiredService<ILoginAttempts>();

        for (var index = 0; index < MfaSaturationEntries; index++)
        {
            mfaAttempts.RecordFailure(Guid.CreateVersion7());
        }

        var overflowAdmin = Guid.CreateVersion7();
        for (var failure = 0; failure < 10; failure++)
        {
            mfaAttempts.RecordFailure(overflowAdmin);
        }

        mfaAttempts.GetBlock(overflowAdmin).Should().BeNull();

        const string email = "isolated-login@example.test";
        const string origin = "198.51.100.30";
        for (var failure = 0; failure < 5; failure++)
        {
            loginAttempts.Complete(email, origin, validCredentials: false);
        }

        loginAttempts.GetBlock(email, origin).Should().Be(TimeSpan.FromMinutes(15));
    }

    [Fact(DisplayName = nameof(LoginAttemptsLocksOriginAgainAfterClear))]
    public async Task LoginAttemptsLocksOriginAgainAfterClear()
    {
        await using var host = TrustedProxyHost();
        using var client = CreateClient(host.Server);
        const string origin = "198.51.100.40";

        await FailLoginFiveTimesAsync(client, VictimEmail, origin);
        using var initialLock = await PostLoginAsync(client, VictimEmail, "wrong-password", origin);
        await ExpectTooManyAttemptsAsync(initialLock, TimeSpan.FromMinutes(15));

        host.Services.GetRequiredService<ILoginAttempts>().Clear(VictimEmail);

        await FailLoginFiveTimesAsync(client, VictimEmail, origin);
        using var relocked = await PostLoginAsync(client, VictimEmail, "wrong-password", origin);
        await ExpectTooManyAttemptsAsync(relocked, TimeSpan.FromMinutes(15));
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> TrustedProxyHost()
        => fixture.WithRateLimit(1000).WithWebHostBuilder(builder =>
            builder.UseSetting("Network:TrustedProxies", "192.0.2.0/24"));

    private static HttpClient CreateClient(TestServer server)
        => new(server.CreateHandler(context => context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.1")))
        {
            BaseAddress = server.BaseAddress
        };

    private static void SaturateLoginCache(ILoginAttempts loginAttempts)
    {
        for (var index = 0; index < LoginSaturationEntries; index++)
        {
            loginAttempts.Complete($"noise-{index}@example.test", "198.51.100.1", validCredentials: false);
        }
    }

    private async Task<string> EnableMfaAsync(IServiceProvider services, HttpClient client)
    {
        await using var scope = services.CreateAsyncScope();
        var provision = scope.ServiceProvider.GetRequiredService<IProvisionAdmin>();
        var provisioned = await provision.ExecuteAsync(new(AdminEmail, "Cache Isolation Admin"), Cancellation);
        provisioned.IsSuccess.Should().BeTrue();

        await fixture.DispatchAsync(Cancellation);
        var mail = fixture.Mailbox.Messages.Single(message => message.Recipient == AdminEmail);
        var url = new Uri(mail.Text.Split('\n').Last());
        var token = QueryHelpers.ParseQuery(url.Query)["token"].ToString();
        using var reset = await client.PostAsJsonAsync($"{Auth}/password-resets", new { token, newPassword = TestPassword }, Cancellation);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var challenge = await LoginAdminAsync(client);
        using var enrollResponse = await client.PostAsJsonAsync($"{Auth}/mfa/enroll", new { challenge.ChallengeToken }, Cancellation);
        enrollResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var enrollment = (await enrollResponse.Content.ReadFromJsonAsync<MfaEnrollmentOutput>(Cancellation))!;

        using var verifyResponse = await VerifyAsync(client, challenge, Totp(enrollment.Secret, DateTimeOffset.UtcNow));
        verifyResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        return enrollment.Secret;
    }

    private static async Task FailLoginFiveTimesAsync(HttpClient client, string email, string origin)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var denied = await PostLoginAsync(client, email, "wrong-password", origin);
            await ExpectProblemAsync(denied, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        }
    }

    private static async Task<MfaChallengeOutput> LoginAdminAsync(HttpClient client)
    {
        using var response = await PostLoginAsync(client, AdminEmail, TestPassword, "198.51.100.20");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = (await response.Content.ReadFromJsonAsync<LoginOutput>(Cancellation))!;
        login.Type.Should().Be("mfaChallenge");
        return login.MfaChallenge!;
    }

    private static async Task FailMfaCodesAsync(HttpClient client, MfaChallengeOutput challenge, string secret, int count)
    {
        var wrong = WrongCode(secret);
        for (var attempt = 0; attempt < count; attempt++)
        {
            using var rejected = await VerifyAsync(client, challenge, wrong);
            await ExpectProblemAsync(rejected, HttpStatusCode.Unauthorized, "ACCOUNTS_MFA_CODE_INVALID");
        }
    }

    private static Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string email, string password, string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"{Auth}/login")
        {
            Content = JsonContent.Create(new { email, password })
        };
        request.Headers.Add(ForwardedFor, origin);
        return SendAndDisposeAsync(client, request);
    }

    private static async Task<HttpResponseMessage> SendAndDisposeAsync(HttpClient client, HttpRequestMessage request)
    {
        using (request)
        {
            return await client.SendAsync(request, Cancellation);
        }
    }

    private static Task<HttpResponseMessage> VerifyAsync(HttpClient client, MfaChallengeOutput challenge, string code)
        => client.PostAsJsonAsync($"{Auth}/mfa/verify", new { challenge.ChallengeToken, code }, Cancellation);

    private static async Task ExpectTooManyAttemptsAsync(HttpResponseMessage response, TimeSpan retryAfter)
    {
        await ExpectProblemAsync(response, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");
        response.Headers.RetryAfter?.Delta.Should().Be(retryAfter);
    }

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        problem.GetProperty("code").GetString().Should().Be(code);
    }

    private static string WrongCode(string secret)
    {
        var now = DateTimeOffset.UtcNow;
        var nearCodes = Enumerable.Range(-3, 7).Select(offset => Totp(secret, now.AddSeconds(30 * offset))).ToHashSet();
        return Enumerable.Range(0, 8).Select(candidate => candidate.ToString("D6", CultureInfo.InvariantCulture))
            .First(candidate => !nearCodes.Contains(candidate));
    }

    private static string Totp(string secret, DateTimeOffset time)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var key = new List<byte>();
        var value = 0;
        var bits = 0;
        foreach (var character in secret.TrimEnd('='))
        {
            value = (value << 5) | alphabet.IndexOf(character);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                key.Add((byte)(value >> bits));
            }
        }

        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, time.ToUnixTimeSeconds() / 30);
        var digest = HMACSHA1.HashData(key.ToArray(), counter);
        var offset = digest[^1] & 15;
        var number = BinaryPrimitives.ReadInt32BigEndian(digest.AsSpan(offset)) & int.MaxValue;
        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }
}
