using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Infra.Data.Identity;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - Google")]
public sealed class GoogleLoginTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string Email = "google-creator@example.test";
    private const string Terms = "2026-12-01";
    private const string Subject = "google-subject";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = nameof(FirstLoginRequiresSignupWithoutWritingAnAccount))]
    public async Task FirstLoginRequiresSignupWithoutWritingAnAccount()
    {
        var token = IssueTestToken();
        using var response = await LoginAsync(token);
        await ExpectProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_GOOGLE_SIGNUP_REQUIRED");

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<Account>().CountAsync(Cancellation)).Should().Be(0);
        (await db.Set<AccountCredential>().CountAsync(Cancellation)).Should().Be(0);
        (await db.OutboxMessages.CountAsync(Cancellation)).Should().Be(0);
    }

    [Fact(DisplayName = nameof(SignupRequiresAdultAndCurrentTermsThenCreatesConfirmedGoogleAccount))]
    public async Task SignupRequiresAdultAndCurrentTermsThenCreatesConfirmedGoogleAccount()
    {
        var token = IssueTestToken();
        using var underage = await LoginAsync(token, Signup(isAdult: false));
        await ExpectProblemAsync(underage, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_ADULT_DECLARATION_REQUIRED");

        using var oldTerms = await LoginAsync(token, Signup(terms: "2025-12-01"));
        await ExpectProblemAsync(oldTerms, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TERMS_VERSION_OUTDATED");

        using var signup = await LoginAsync(token, Signup());
        var current = await ReadCurrentAccountAsync(signup);
        current.GetProperty("emailConfirmed").GetBoolean().Should().BeTrue();
        current.GetProperty("terms").GetProperty("acceptedVersion").GetString().Should().Be(Terms);
        AssertMethods(current, "google");

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var account = await db.Set<Account>().SingleAsync(Cancellation);
        account.Name.Should().Be("Criadora Google");
        account.Role.Should().Be("creator");
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AccountCredential>>();
        var credential = await users.FindByLoginAsync("Google", Subject);
        credential.Should().NotBeNull();
        credential!.Id.Should().Be(account.Id);
        credential.PasswordHash.Should().BeNull();

        var created = await db.OutboxMessages.SingleAsync(Cancellation);
        created.Type.Should().Be(AccountCreated.Type);
        using var payload = JsonDocument.Parse(created.Payload);
        payload.RootElement.GetProperty("method").GetString().Should().Be("google");
        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(ConcurrentSignupKeepsOneAccountAndReturningLoginUsesGoogleSubject))]
    public async Task ConcurrentSignupKeepsOneAccountAndReturningLoginUsesGoogleSubject()
    {
        var longSubject = new string('s', 180);
        var firstToken = IssueTestToken(subject: longSubject);
        var changedEmailToken = IssueTestToken(email: "changed@example.test", subject: longSubject);
        var responses = await Task.WhenAll(LoginAsync(firstToken, Signup()), LoginAsync(changedEmailToken, Signup()));
        using var first = responses[0];
        using var second = responses[1];
        var original = await ReadCurrentAccountAsync(first);
        var concurrent = await ReadCurrentAccountAsync(second);
        original.GetProperty("id").GetGuid().Should().Be(concurrent.GetProperty("id").GetGuid());

        using var returning = await LoginAsync(IssueTestToken(email: "another-address@example.test", subject: longSubject));
        var current = await ReadCurrentAccountAsync(returning);
        current.GetProperty("id").GetGuid().Should().Be(original.GetProperty("id").GetGuid());
        current.GetProperty("email").GetString().Should().Be(original.GetProperty("email").GetString());

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<Account>().CountAsync(Cancellation)).Should().Be(1);
        (await db.OutboxMessages.CountAsync(Cancellation)).Should().Be(1);
    }

    [Fact(DisplayName = nameof(LinksPasswordAccountByNormalizedEmailAndConfirmsItOnce))]
    public async Task LinksPasswordAccountByNormalizedEmailAndConfirmsItOnce()
    {
        await RegisterPasswordAccountAsync();
        var token = IssueTestToken(email: Email.ToUpperInvariant());
        using var linked = await LoginAsync(token);
        var current = await ReadCurrentAccountAsync(linked);
        current.GetProperty("emailConfirmed").GetBoolean().Should().BeTrue();
        AssertMethods(current, "password", "google");
        current.GetProperty("name").GetString().Should().Be("Conta com senha");

        using var repeated = await LoginAsync(token);
        repeated.StatusCode.Should().Be(HttpStatusCode.OK);

        using var otherSubject = await LoginAsync(IssueTestToken(subject: "different-google-subject"));
        await ExpectProblemAsync(otherSubject, HttpStatusCode.Unauthorized, "ACCOUNTS_GOOGLE_TOKEN_INVALID");

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var confirmed = await db.OutboxMessages.SingleAsync(message => message.Type == EmailConfirmed.Type, Cancellation);
        using var payload = JsonDocument.Parse(confirmed.Payload);
        payload.RootElement.GetProperty("accountId").GetGuid().Should().Be(current.GetProperty("id").GetGuid());
    }

    [Fact(DisplayName = nameof(RejectsAnInvalidGoogleToken))]
    public async Task RejectsAnInvalidGoogleToken()
    {
        using var response = await LoginAsync("invalid-google-token", Signup());
        await ExpectProblemAsync(response, HttpStatusCode.Unauthorized, "ACCOUNTS_GOOGLE_TOKEN_INVALID");
    }

    [Fact(DisplayName = nameof(SuspendedAccountIsNotLinkedConfirmedOrSignedIn))]
    [Trait("EndToEnd", "Accounts - Hardening Access")]
    public async Task SuspendedAccountIsNotLinkedConfirmedOrSignedIn()
    {
        await RegisterPasswordAccountAsync();
        await SetAccountStateAsync("creator", "suspended");
        using var response = await LoginAsync(IssueTestToken());
        await ExpectProblemAsync(response, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<Account>().SingleAsync(Cancellation)).EmailConfirmed.Should().BeFalse();
        (await db.Set<AccountCredential>().SingleAsync(Cancellation)).EmailConfirmed.Should().BeFalse();
        (await db.Set<IdentityUserLogin<Guid>>().AnyAsync(Cancellation)).Should().BeFalse();
        (await db.OutboxMessages.AnyAsync(message => message.Type == EmailConfirmed.Type, Cancellation)).Should().BeFalse();
        (await db.Set<RefreshToken>().CountAsync(Cancellation)).Should().Be(0);
    }

    [Fact(DisplayName = nameof(AdminReceivesAnMfaChallengeInsteadOfSession))]
    public async Task AdminReceivesAnMfaChallengeInsteadOfSession()
    {
        await RegisterPasswordAccountAsync();
        await SetAccountStateAsync("admin", "active");
        using var response = await LoginAsync(IssueTestToken());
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
        (await db.Set<MfaChallenge>().CountAsync(Cancellation)).Should().Be(1);
    }

    private string IssueTestToken(string email = Email, string subject = Subject)
    {
        var token = Guid.CreateVersion7().ToString("N");
        fixture.Google.Tokens[token] = new(subject, email, "Criadora Google");
        return token;
    }

    private static object Signup(bool isAdult = true, string terms = Terms)
        => new { role = "creator", isAdult, acceptedTermsVersion = terms };

    private Task<HttpResponseMessage> LoginAsync(string idToken, object? signup = null)
    {
        var request = signup is null ? (object)new { idToken } : new { idToken, signup };
        return fixture.Client.PostAsJsonAsync("/api/v1/auth/google-login", request, Cancellation);
    }

    private async Task RegisterPasswordAccountAsync()
    {
        using var response = await fixture.Client.PostAsJsonAsync("/api/v1/accounts",
            new { role = "creator", name = "Conta com senha", email = Email, password = "Google-link-test",
                isAdult = true, acceptedTermsVersion = Terms }, Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    private async Task SetAccountStateAsync(string role, string status)
    {
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE accounts.accounts SET role = {role}, status = {status} WHERE email = {Email}", Cancellation);
    }

    private async Task<JsonElement> ReadCurrentAccountAsync(HttpResponseMessage login)
    {
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        login.Headers.CacheControl?.NoStore.Should().BeTrue();
        var result = await ReadAsync(login);
        result.GetProperty("type").GetString().Should().Be("session");
        var access = result.GetProperty("session").GetProperty("accessToken").GetString();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/accounts/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        using var current = await fixture.Client.SendAsync(request, Cancellation);
        current.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(current);
    }

    private static void AssertMethods(JsonElement account, params string[] methods)
        => account.GetProperty("loginMethods").EnumerateArray().Select(value => value.GetString()).Should().Equal(methods);

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        (await ReadAsync(response)).GetProperty("code").GetString().Should().Be(code);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Cancellation));
        return json.RootElement.Clone();
    }
}
