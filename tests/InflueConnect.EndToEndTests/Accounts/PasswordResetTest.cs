using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Infra.Data.Identity;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - PasswordReset")]
public sealed class PasswordResetTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string RequestsPath = "/api/v1/auth/password-reset-requests";
    private const string ResetPath = "/api/v1/auth/password-resets";
    private const string LoginPath = "/api/v1/auth/login";
    private const string RefreshPath = "/api/v1/auth/refresh";
    private const string OriginalPassword = "Initial-password-for-test";
    private const string NewPassword = "Replacement-password-for-test";
    private const string InvalidTokenCode = "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = nameof(OnlyAnExistingAccountReceivesMailAndBothRequestsRespondTheSame))]
    public async Task OnlyAnExistingAccountReceivesMailAndBothRequestsRespondTheSame()
    {
        var existing = await RegisterAsync();
        using var known = await RequestAsync(existing.ToUpperInvariant());
        using var unknown = await RequestAsync("unknown@example.test");
        known.StatusCode.Should().Be(HttpStatusCode.Accepted);
        unknown.StatusCode.Should().Be(known.StatusCode);
        known.Headers.Location.Should().BeNull();
        unknown.Headers.Location.Should().BeNull();
        (await known.Content.ReadAsByteArrayAsync(Cancellation)).Should().BeEmpty();
        (await unknown.Content.ReadAsByteArrayAsync(Cancellation)).Should().BeEmpty();
        fixture.Mailbox.Messages.Should().BeEmpty();

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var message = await db.OutboxMessages.SingleAsync(item => item.Type == PasswordResetRequested.Type, Cancellation);
        using var payload = JsonDocument.Parse(message.Payload);
        payload.RootElement.EnumerateObject().Select(property => property.Name)
            .Should().BeEquivalentTo(["accountId", "eventId", "occurredOn"]);
        (await db.Set<OneTimeToken>().AnyAsync(item => item.Purpose == OneTimeToken.PasswordReset, Cancellation))
            .Should().BeFalse();

        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().ContainSingle(email => email.Subject == "Redefina sua senha na InflueConnect");
        fixture.Mailbox.Messages.Should().OnlyContain(email => email.Recipient == existing);

        var rawToken = ReadResetToken();
        rawToken.Should().MatchRegex("^pwr_[0-9a-f]{64}$");
        var issued = await db.Set<OneTimeToken>().SingleAsync(item => item.Purpose == OneTimeToken.PasswordReset, Cancellation);
        issued.Hash.Should().Be(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))));
        issued.ExpiresAt.Should().Be(fixture.Clock.GetUtcNow().AddHours(1));
    }

    [Fact(DisplayName = nameof(ChangesPasswordAndRevokesAllPreviouslyIssuedRefreshFamilies))]
    public async Task ChangesPasswordAndRevokesAllPreviouslyIssuedRefreshFamilies()
    {
        var email = await RegisterAsync();
        var firstDevice = await SignInAsync(email, OriginalPassword);
        var secondDevice = await SignInAsync(email, OriginalPassword);
        var otherAccount = await SignInAsync(await RegisterAsync(), OriginalPassword);
        var token = await RequestAndDeliverAsync(email);

        using var reset = await ResetAsync(token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var rejectedLogin = await LoginAsync(email, OriginalPassword);
        await ExpectProblemAsync(rejectedLogin, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        await SignInAsync(email, NewPassword);

        foreach (var refreshToken in new[] { firstDevice, secondDevice })
        {
            using var rejectedRefresh = await RefreshAsync(refreshToken);
            await ExpectProblemAsync(rejectedRefresh, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
        }

        using var unaffected = await RefreshAsync(otherAccount);
        unaffected.StatusCode.Should().Be(HttpStatusCode.OK);
        using var replay = await ResetAsync(token);
        await ExpectProblemAsync(replay, HttpStatusCode.UnprocessableEntity, InvalidTokenCode);
    }

    [Fact(DisplayName = nameof(PasswordResetInvalidatesAccessAndAllowsLoginWithNewPassword))]
    [Trait("EndToEnd", "Accounts - Hardening Access")]
    public async Task PasswordResetInvalidatesAccessAndAllowsLoginWithNewPassword()
    {
        var email = await RegisterAsync();
        using var originalLogin = await LoginAsync(email, OriginalPassword);
        var originalToken = await ReadAccessTokenAsync(originalLogin);
        using var beforeReset = await ReadCurrentAccountAsync(originalToken);
        beforeReset.StatusCode.Should().Be(HttpStatusCode.OK);

        using var reset = await ResetAsync(await RequestAndDeliverAsync(email));
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var expired = await ReadCurrentAccountAsync(originalToken);
        await ExpectProblemAsync(expired, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");

        using var newLogin = await LoginAsync(email, NewPassword);
        using var current = await ReadCurrentAccountAsync(await ReadAccessTokenAsync(newLogin));
        current.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(RejectsPasswordsOutsideThePolicyWithoutConsumingTheToken))]
    public async Task RejectsPasswordsOutsideThePolicyWithoutConsumingTheToken()
    {
        var email = await RegisterAsync();
        var token = await RequestAndDeliverAsync(email);

        foreach (var password in new[] { "short", email.ToUpperInvariant(), new string('p', 129) })
        {
            using var rejected = await ResetAsync(token, password);
            await ExpectProblemAsync(rejected, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_PASSWORD_POLICY");
        }

        using var reset = await ResetAsync(token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = nameof(RejectsTheTokenAtOneHour))]
    public async Task RejectsTheTokenAtOneHour()
    {
        var token = await RequestAndDeliverAsync(await RegisterAsync());
        fixture.Clock.Advance(TimeSpan.FromHours(1));
        using var expired = await ResetAsync(token);
        await ExpectProblemAsync(expired, HttpStatusCode.UnprocessableEntity, InvalidTokenCode);
    }

    [Fact(DisplayName = nameof(ReplacesPreviousResetLinkWithoutReplacingConfirmation))]
    public async Task ReplacesPreviousResetLinkWithoutReplacingConfirmation()
    {
        var email = await RegisterAsync();
        var first = await RequestAndDeliverAsync(email);
        var latest = await RequestAndDeliverAsync(email);
        latest.Should().NotBe(first);

        var confirmationEmail = fixture.Mailbox.Messages.Single(message => message.Subject.StartsWith("Confirme", StringComparison.Ordinal));
        var confirmationToken = ReadToken(confirmationEmail.Text, "/confirmar-email");
        using var wrongPurpose = await ResetAsync(confirmationToken);
        await ExpectProblemAsync(wrongPurpose, HttpStatusCode.UnprocessableEntity, InvalidTokenCode);

        using var replaced = await ResetAsync(first);
        await ExpectProblemAsync(replaced, HttpStatusCode.UnprocessableEntity, InvalidTokenCode);
        using var reset = await ResetAsync(latest);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var confirmed = await fixture.Client.PostAsJsonAsync(
            "/api/v1/accounts/email-confirmations", new { token = confirmationToken }, Cancellation);
        confirmed.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = nameof(GuidesGoogleOnlyAccountsAndLetsThemSetAPassword))]
    public async Task GuidesGoogleOnlyAccountsAndLetsThemSetAPassword()
    {
        var email = await RegisterAsync();
        await using (var scope = fixture.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AccountCredential>>();
            var user = await users.FindByEmailAsync(email);
            user.Should().NotBeNull();
            (await users.RemovePasswordAsync(user!)).Succeeded.Should().BeTrue();
            (await users.AddLoginAsync(user!, new UserLoginInfo("Google", "google-test-subject", "Google")))
                .Succeeded.Should().BeTrue();
        }

        var token = await RequestAndDeliverAsync(email);
        fixture.Mailbox.Messages.Last().Text.Should().Contain("entrar com o Google").And.Contain("definir uma senha");
        using var reset = await ResetAsync(token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await SignInAsync(email, NewPassword);

        await using var verifyScope = fixture.CreateScope();
        var credentials = verifyScope.ServiceProvider.GetRequiredService<UserManager<AccountCredential>>();
        var updated = await credentials.FindByEmailAsync(email);
        (await credentials.GetLoginsAsync(updated!)).Should().ContainSingle(login => login.LoginProvider == "Google");
    }

    [Fact(DisplayName = nameof(ConcurrentSubmissionsCanConsumeTheTokenOnlyOnce))]
    public async Task ConcurrentSubmissionsCanConsumeTheTokenOnlyOnce()
    {
        var token = await RequestAndDeliverAsync(await RegisterAsync());
        var responses = await Task.WhenAll(ResetAsync(token), ResetAsync(token));
        using var first = responses[0];
        using var second = responses[1];
        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.NoContent, HttpStatusCode.UnprocessableEntity]);
        var rejected = responses.Single(response => !response.IsSuccessStatusCode);
        await ExpectProblemAsync(rejected, HttpStatusCode.UnprocessableEntity, InvalidTokenCode);
    }

    [Fact(DisplayName = nameof(RedeliveryAfterAcknowledgementLossKeepsTheEmailedLink))]
    public async Task RedeliveryAfterAcknowledgementLossKeepsTheEmailedLink()
    {
        var token = await RequestAndDeliverAsync(await RegisterAsync());
        await using (var scope = fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE accounts.outbox_messages SET processed_on = NULL WHERE type = {PasswordResetRequested.Type}", Cancellation);
        }

        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().ContainSingle(email => email.Subject == "Redefina sua senha na InflueConnect");
        using var reset = await ResetAsync(token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = nameof(IdentityRejectionDoesNotConsumeTheTokenOrReturnAnInternalError))]
    public async Task IdentityRejectionDoesNotConsumeTheTokenOrReturnAnInternalError()
    {
        var email = await RegisterAsync();
        var token = await RequestAndDeliverAsync(email);
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE accounts.identity_users SET email = 'invalid' WHERE normalized_email = {email.ToUpperInvariant()}", Cancellation);

        using var rejected = await ResetAsync(token);
        await ExpectProblemAsync(rejected, HttpStatusCode.UnprocessableEntity, InvalidTokenCode);

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE accounts.identity_users SET email = {email} WHERE normalized_email = {email.ToUpperInvariant()}", Cancellation);
        using var reset = await ResetAsync(token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = nameof(ClearsTemporaryLoginBlockAfterSuccessfulPasswordReset))]
    public async Task ClearsTemporaryLoginBlockAfterSuccessfulPasswordReset()
    {
        var email = await RegisterAsync();
        for (var failure = 0; failure < 5; failure++)
        {
            using var denied = await LoginAsync(email, "Wrong-password");
            await ExpectProblemAsync(denied, HttpStatusCode.Unauthorized, "ACCOUNTS_INVALID_CREDENTIALS");
        }

        using var blocked = await LoginAsync(email.ToUpperInvariant(), OriginalPassword);
        await ExpectProblemAsync(blocked, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");
        blocked.Headers.RetryAfter?.Delta.Should().Be(TimeSpan.FromMinutes(15));

        var token = await RequestAndDeliverAsync(email);
        using var invalidReset = await ResetAsync(token, "short");
        await ExpectProblemAsync(invalidReset, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_PASSWORD_POLICY");
        using var stillBlocked = await LoginAsync(email, OriginalPassword);
        await ExpectProblemAsync(stillBlocked, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");

        using var reset = await ResetAsync(token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await SignInAsync(email, NewPassword);
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"reset-{Guid.CreateVersion7():N}@example.test";
        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/v1/accounts",
            new { email, role = "creator", password = OriginalPassword, name = "Conta de teste", isAdult = true, acceptedTermsVersion = "2026-12-01" },
            Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return email;
    }

    private async Task<string> RequestAndDeliverAsync(string email)
    {
        using var response = await RequestAsync(email);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        await fixture.DispatchAsync(Cancellation);
        return ReadResetToken();
    }

    private string ReadResetToken()
        => ReadToken(fixture.Mailbox.Messages.Last(email => email.Subject == "Redefina sua senha na InflueConnect").Text, "/redefinir-senha");

    private static string ReadToken(string body, string expectedPath)
    {
        var url = new Uri(body.Split('\n')[^1]);
        url.GetLeftPart(UriPartial.Authority).Should().Be("http://localhost:3000");
        url.AbsolutePath.Should().Be(expectedPath);
        return QueryHelpers.ParseQuery(url.Query)["token"].ToString();
    }

    private Task<HttpResponseMessage> RequestAsync(string email)
        => fixture.Client.PostAsJsonAsync(RequestsPath, new { email }, Cancellation);

    private Task<HttpResponseMessage> ResetAsync(string token, string newPassword = NewPassword)
        => fixture.Client.PostAsJsonAsync(ResetPath, new { token, newPassword }, Cancellation);

    private Task<HttpResponseMessage> LoginAsync(string email, string password)
        => fixture.Client.PostAsJsonAsync(LoginPath, new { email, password }, Cancellation);

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken)
        => fixture.Client.PostAsJsonAsync(RefreshPath, new { refreshToken }, Cancellation);

    private async Task<string> SignInAsync(string email, string password)
    {
        using var response = await LoginAsync(email, password);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        return body.GetProperty("session").GetProperty("refreshToken").GetString()!;
    }

    private static async Task<string> ReadAccessTokenAsync(HttpResponseMessage login)
    {
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var output = await login.Content.ReadFromJsonAsync<LoginOutput>(Cancellation);
        return output!.Session!.AccessToken;
    }

    private async Task<HttpResponseMessage> ReadCurrentAccountAsync(string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/accounts/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await fixture.Client.SendAsync(request, Cancellation);
    }

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        body.GetProperty("code").GetString().Should().Be(code);
    }
}
