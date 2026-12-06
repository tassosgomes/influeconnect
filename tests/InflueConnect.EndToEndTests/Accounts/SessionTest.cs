using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - Session")]
public sealed class SessionTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string LoginPath = "/api/v1/auth/login";
    private const string RefreshPath = "/api/v1/auth/refresh";
    private const string LogoutPath = "/api/v1/auth/logout";
    private const string CurrentAccountPath = "/api/v1/accounts/me";
    private const string ResendPath = "/api/v1/accounts/me/email-confirmation-requests";
    private const string Password = "Session-test-password";
    private const string WrongPassword = "Wrong-password";
    private const string TermsVersion = "2026-12-01";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory(DisplayName = nameof(SignsInAndReturnsTheCurrentAccount))]
    [InlineData("creator")]
    [InlineData("advertiser")]
    public async Task SignsInAndReturnsTheCurrentAccount(string role)
    {
        var email = await RegisterAsync(role);
        var now = fixture.Clock.GetUtcNow();
        var session = await SignInAsync(email.ToUpperInvariant());
        session.GetProperty("tokenType").GetString().Should().Be("Bearer");
        session.GetProperty("accessTokenExpiresAt").GetDateTimeOffset().Should().Be(now.AddMinutes(15));
        session.GetProperty("refreshTokenExpiresAt").GetDateTimeOffset().Should().Be(now.AddDays(30));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(AccessToken(session));
        jwt.Claims.Single(claim => claim.Type == "role").Value.Should().Be(role);
        jwt.Claims.Should().NotContain(claim => claim.Value == email);
        jwt.ValidTo.Should().Be(now.AddMinutes(15).UtcDateTime);

        using var response = await WithBearerAsync(HttpMethod.Get, CurrentAccountPath, AccessToken(session));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var account = await ReadAsync(response);
        account.GetProperty("id").GetString().Should().Be(jwt.Subject);
        account.GetProperty("role").GetString().Should().Be(role);
        account.GetProperty("email").GetString().Should().Be(email);
        account.GetProperty("emailConfirmed").GetBoolean().Should().BeFalse();
        account.GetProperty("loginMethods").EnumerateArray().Select(value => value.GetString()).Should().Equal("password");
        account.GetProperty("createdAt").GetDateTimeOffset().Should().Be(now);
        account.GetProperty("terms").GetProperty("upToDate").GetBoolean().Should().BeTrue();
        account.GetProperty("terms").GetProperty("acceptedVersion").GetString().Should().Be(TermsVersion);
    }

    [Fact(DisplayName = nameof(DoesNotRevealWhetherAnEmailExists))]
    public async Task DoesNotRevealWhetherAnEmailExists()
    {
        var registered = await RegisterAsync();
        using var existing = await LoginAsync(registered, WrongPassword);
        using var missing = await LoginAsync(NewEmail(), WrongPassword);
        var existingProblem = await ExpectProblemAsync(existing, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        var missingProblem = await ExpectProblemAsync(missing, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        var stableProperties = new[] { "type", "title", "status", "detail", "code", "instance" };
        existingProblem.EnumerateObject().Where(property => stableProperties.Contains(property.Name))
            .Select(property => property.ToString())
            .Should().BeEquivalentTo(missingProblem.EnumerateObject().Where(property => stableProperties.Contains(property.Name))
                .Select(property => property.ToString()));
    }

    [Fact(DisplayName = nameof(InvalidStoredPasswordHashIsRejectedWithoutAnInternalError))]
    public async Task InvalidStoredPasswordHashIsRejectedWithoutAnInternalError()
    {
        var email = await RegisterAsync();
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE accounts.identity_users SET password_hash = 'invalid hash!' WHERE email = {email}", Cancellation);

        using var response = await LoginAsync(email, Password);
        await ExpectProblemAsync(response, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
    }

    [Theory(DisplayName = nameof(BlocksOnTheSixthFailureForFifteenMinutes))]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BlocksOnTheSixthFailureForFifteenMinutes(bool exists)
    {
        var email = exists ? await RegisterAsync() : NewEmail();
        for (var failure = 0; failure < 5; failure++)
        {
            using var denied = await LoginAsync(email, WrongPassword);
            await ExpectProblemAsync(denied, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        }

        using var blocked = await LoginAsync(email.ToUpperInvariant(), WrongPassword);
        await ExpectProblemAsync(blocked, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");
        blocked.Headers.RetryAfter?.Delta.Should().Be(TimeSpan.FromMinutes(15));

        fixture.Clock.Advance(TimeSpan.FromMinutes(14));
        using var stillBlocked = await LoginAsync(email, exists ? Password : WrongPassword);
        await ExpectProblemAsync(stillBlocked, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");
        stillBlocked.Headers.RetryAfter?.Delta.Should().Be(TimeSpan.FromMinutes(1));

        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        if (exists)
        {
            await SignInAsync(email);
        }
        else
        {
            using var denied = await LoginAsync(email, WrongPassword);
            await ExpectProblemAsync(denied, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        }
    }

    [Fact(DisplayName = nameof(RejectsSuspendedAccountAtLogin))]
    public async Task RejectsSuspendedAccountAtLogin()
    {
        var email = await RegisterAsync();
        await UpdateAccountAsync(email, "creator", "suspended");
        using var response = await LoginAsync(email, Password);
        var problem = await ExpectProblemAsync(response, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");
        problem.GetProperty("detail").GetString().Should().Contain("contato@influeconnect.com.br");
    }

    [Fact(DisplayName = nameof(AnExistingAccessTokenStopsWorkingAfterSuspension))]
    public async Task AnExistingAccessTokenStopsWorkingAfterSuspension()
    {
        var email = await RegisterAsync();
        var session = await SignInAsync(email);
        await UpdateAccountAsync(email, "creator", "suspended");
        using var current = await WithBearerAsync(HttpMethod.Get, CurrentAccountPath, AccessToken(session));
        await ExpectProblemAsync(current, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");
        using var resend = await WithBearerAsync(HttpMethod.Post, ResendPath, AccessToken(session));
        await ExpectProblemAsync(resend, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");
        using var refresh = await RefreshAsync(RefreshToken(session));
        await ExpectProblemAsync(refresh, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");
    }

    [Fact(DisplayName = nameof(AdminReceivesOnlyAnMfaChallenge))]
    public async Task AdminReceivesOnlyAnMfaChallenge()
    {
        var email = await RegisterAsync();
        await UpdateAccountAsync(email, "admin", "active");
        using var response = await LoginAsync(email, Password);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await ReadAsync(response);
        result.GetProperty("type").GetString().Should().Be("mfaChallenge");
        result.TryGetProperty("session", out _).Should().BeFalse();
        var challenge = result.GetProperty("mfaChallenge");
        challenge.GetProperty("enrollmentRequired").GetBoolean().Should().BeTrue();
        challenge.GetProperty("expiresAt").GetDateTimeOffset().Should().Be(fixture.Clock.GetUtcNow().AddMinutes(5));

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<RefreshToken>().CountAsync(Cancellation)).Should().Be(0);
        var stored = await db.Set<MfaChallenge>().SingleAsync(Cancellation);
        stored.Hash.Should().NotBe(challenge.GetProperty("challengeToken").GetString());
        stored.Attempts.Should().Be(0);
    }

    [Fact(DisplayName = nameof(RequiresAValidBearerOnProtectedRoutes))]
    public async Task RequiresAValidBearerOnProtectedRoutes()
    {
        using var current = await fixture.Client.GetAsync(CurrentAccountPath, Cancellation);
        await ExpectProblemAsync(current, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");
        current.Headers.WwwAuthenticate.Should().ContainSingle().Which.Scheme.Should().Be("Bearer");
        using var logout = await fixture.Client.PostAsJsonAsync(LogoutPath, new { refreshToken = "unused" }, Cancellation);
        await ExpectProblemAsync(logout, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");
        using var resend = await fixture.Client.PostAsync(ResendPath, null, Cancellation);
        await ExpectProblemAsync(resend, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");
        using var invalid = await WithBearerAsync(HttpMethod.Get, CurrentAccountPath, "invalid-jwt");
        await ExpectProblemAsync(invalid, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");
    }

    [Fact(DisplayName = nameof(RotatesRefreshAfterTheAccessTokenExpires))]
    public async Task RotatesRefreshAfterTheAccessTokenExpires()
    {
        var session = await SignInAsync(await RegisterAsync());
        fixture.Clock.Advance(TimeSpan.FromMinutes(15));
        using var expired = await WithBearerAsync(HttpMethod.Get, CurrentAccountPath, AccessToken(session));
        await ExpectProblemAsync(expired, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");

        using var refresh = await RefreshAsync(RefreshToken(session));
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        var renewed = await ReadAsync(refresh);
        RefreshToken(renewed).Should().NotBe(RefreshToken(session));
        renewed.GetProperty("accessTokenExpiresAt").GetDateTimeOffset().Should().Be(fixture.Clock.GetUtcNow().AddMinutes(15));
        using var current = await WithBearerAsync(HttpMethod.Get, CurrentAccountPath, AccessToken(renewed));
        current.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(ReusingAConsumedTokenRevokesItsFamilyOnly))]
    public async Task ReusingAConsumedTokenRevokesItsFamilyOnly()
    {
        var email = await RegisterAsync();
        var deviceOne = await SignInAsync(email);
        var deviceTwo = await SignInAsync(email);
        using var refresh = await RefreshAsync(RefreshToken(deviceOne));
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = await ReadAsync(refresh);
        using var replay = await RefreshAsync(RefreshToken(deviceOne));
        await ExpectProblemAsync(replay, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
        using var revoked = await RefreshAsync(RefreshToken(rotated));
        await ExpectProblemAsync(revoked, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
        using var independent = await RefreshAsync(RefreshToken(deviceTwo));
        independent.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(ConcurrentRefreshCannotLeaveAUsableDescendantAfterReplay))]
    public async Task ConcurrentRefreshCannotLeaveAUsableDescendantAfterReplay()
    {
        var session = await SignInAsync(await RegisterAsync());
        var responses = await Task.WhenAll(RefreshAsync(RefreshToken(session)), RefreshAsync(RefreshToken(session)));
        responses.Select(response => response.StatusCode).Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.Unauthorized]);
        using var successful = responses.Single(response => response.IsSuccessStatusCode);
        using var replay = responses.Single(response => !response.IsSuccessStatusCode);
        await ExpectProblemAsync(replay, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
        using var revoked = await RefreshAsync(RefreshToken(await ReadAsync(successful)));
        await ExpectProblemAsync(revoked, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
    }

    [Fact(DisplayName = nameof(RejectsRefreshAtThirtyDays))]
    public async Task RejectsRefreshAtThirtyDays()
    {
        var session = await SignInAsync(await RegisterAsync());
        fixture.Clock.Advance(TimeSpan.FromDays(30));
        using var response = await RefreshAsync(RefreshToken(session));
        await ExpectProblemAsync(response, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
    }

    [Fact(DisplayName = nameof(LogoutRevokesOnlyTheAuthenticatedDevice))]
    public async Task LogoutRevokesOnlyTheAuthenticatedDevice()
    {
        var email = await RegisterAsync();
        var owner = await SignInAsync(email);
        var otherDevice = await SignInAsync(email);
        var differentAccount = await SignInAsync(await RegisterAsync());

        using var foreignLogout = await WithBearerAsync(HttpMethod.Post, LogoutPath, AccessToken(differentAccount),
            new { refreshToken = RefreshToken(owner) });
        foreignLogout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var refresh = await RefreshAsync(RefreshToken(owner));
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = await ReadAsync(refresh);
        using var logout = await WithBearerAsync(HttpMethod.Post, LogoutPath, AccessToken(rotated),
            new { refreshToken = RefreshToken(rotated) });
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var revoked = await RefreshAsync(RefreshToken(rotated));
        await ExpectProblemAsync(revoked, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
        using var independent = await RefreshAsync(RefreshToken(otherDevice));
        independent.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(ResendReplacesTheLinkAndDoesNothingAfterConfirmation))]
    public async Task ResendReplacesTheLinkAndDoesNothingAfterConfirmation()
    {
        var session = await SignInAsync(await RegisterAsync());
        await fixture.DispatchAsync(Cancellation);
        var previous = ReadConfirmationToken();

        using var resend = await WithBearerAsync(HttpMethod.Post, ResendPath, AccessToken(session));
        resend.StatusCode.Should().Be(HttpStatusCode.Accepted);
        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().HaveCount(2);
        var latest = ReadConfirmationToken();
        latest.Should().NotBe(previous);

        using var invalid = await ConfirmAsync(previous);
        await ExpectProblemAsync(invalid, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED");
        using var confirmed = await ConfirmAsync(latest);
        confirmed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var current = await WithBearerAsync(HttpMethod.Get, CurrentAccountPath, AccessToken(session));
        (await ReadAsync(current)).GetProperty("emailConfirmed").GetBoolean().Should().BeTrue();

        using var repeated = await WithBearerAsync(HttpMethod.Post, ResendPath, AccessToken(session));
        repeated.StatusCode.Should().Be(HttpStatusCode.Accepted);
        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().HaveCount(2);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var message = await db.OutboxMessages.SingleAsync(item => item.Type == EmailConfirmationRequested.Type, Cancellation);
        using var payload = JsonDocument.Parse(message.Payload);
        payload.RootElement.EnumerateObject().Select(property => property.Name)
            .Should().BeEquivalentTo(["accountId", "eventId", "occurredOn"]);
        var token = await db.Set<OneTimeToken>().SingleAsync(item => item.ReplacedAt == null, Cancellation);
        token.ExpiresAt.Should().Be(fixture.Clock.GetUtcNow().AddHours(48));
    }

    [Fact(DisplayName = nameof(PublicAuthAndAccountsShareAnIpLimit))]
    public async Task PublicAuthAndAccountsShareAnIpLimit()
    {
        await using var limitedHost = fixture.WithRateLimit(1);
        using var client = limitedHost.CreateClient();
        using var first = await client.PostAsJsonAsync(LoginPath, new { email = NewEmail(), password = Password }, Cancellation);
        await ExpectProblemAsync(first, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        using var rejected = await client.PostAsJsonAsync("/api/v1/accounts/email-confirmations", new { token = "unused" }, Cancellation);
        await ExpectProblemAsync(rejected, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");
        rejected.Headers.RetryAfter?.Delta.Should().BeGreaterThan(TimeSpan.Zero);
    }

    private async Task<string> RegisterAsync(string role = "creator")
    {
        var email = NewEmail();
        using var response = await fixture.Client.PostAsJsonAsync("/api/v1/accounts",
            new { email, role, password = Password, name = "Conta de teste", isAdult = true, acceptedTermsVersion = TermsVersion },
            Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return email;
    }

    private async Task UpdateAccountAsync(string email, string role, string status)
    {
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE accounts.accounts SET role = {role}, status = {status} WHERE email = {email}", Cancellation);
    }

    private async Task<JsonElement> SignInAsync(string email)
    {
        using var response = await LoginAsync(email, Password);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = await ReadAsync(response);
        login.GetProperty("type").GetString().Should().Be("session");
        login.TryGetProperty("mfaChallenge", out _).Should().BeFalse();
        return login.GetProperty("session");
    }

    private async Task<HttpResponseMessage> WithBearerAsync(HttpMethod method, string path, string bearer, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await fixture.Client.SendAsync(request, Cancellation);
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password)
        => fixture.Client.PostAsJsonAsync(LoginPath, new { email, password }, Cancellation);

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken)
        => fixture.Client.PostAsJsonAsync(RefreshPath, new { refreshToken }, Cancellation);

    private Task<HttpResponseMessage> ConfirmAsync(string token)
        => fixture.Client.PostAsJsonAsync("/api/v1/accounts/email-confirmations", new { token }, Cancellation);

    private string ReadConfirmationToken()
        => QueryHelpers.ParseQuery(new Uri(fixture.Mailbox.Messages.Last().Text.Split('\n')[^1]).Query)["token"].ToString();

    private static async Task<JsonElement> ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var problem = await ReadAsync(response);
        problem.GetProperty("code").GetString().Should().Be(code);
        return problem;
    }

    private static Task<JsonElement> ReadAsync(HttpResponseMessage response)
        => response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

    private static string AccessToken(JsonElement session) => session.GetProperty("accessToken").GetString()!;

    private static string RefreshToken(JsonElement session) => session.GetProperty("refreshToken").GetString()!;

    private static string NewEmail() => $"{Guid.CreateVersion7():N}@example.test";
}
