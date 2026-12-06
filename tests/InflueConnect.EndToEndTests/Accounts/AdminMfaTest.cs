using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.EnrollMfa;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Identity;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - AdminMfa")]
public sealed class AdminMfaTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string Auth = "/api/v1/auth";
    private const string AdminEmail = "admin-mfa@example.test";
    private const string TestPassword = "admin-test-only-password";
    private const string InvalidChallengeCode = "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = nameof(ProvisionsConfirmedAdminWithoutPasswordAndQueuesSetupEmail))]
    public async Task ProvisionsConfirmedAdminWithoutPasswordAndQueuesSetupEmail()
    {
        await ProvisionAsync();
        await using var scope = fixture.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AccountsDbContext>();
        var account = await db.Set<Account>().Include(item => item.TermsAcceptances).SingleAsync(Cancellation);
        var credential = await db.Set<AccountCredential>().SingleAsync(Cancellation);
        var terms = await services.GetRequiredService<ITermsVersions>().GetCurrentAsync(Cancellation);

        account.Role.Should().Be("admin");
        account.EmailConfirmed.Should().BeTrue();
        credential.Id.Should().Be(account.Id);
        credential.EmailConfirmed.Should().BeTrue();
        credential.PasswordHash.Should().BeNull();
        account.TermsAcceptances.Should().ContainSingle(acceptance =>
            acceptance.IsOperational && acceptance.Version == terms.Version);
        (await db.OutboxMessages.SingleAsync(Cancellation)).Type.Should().Be(PasswordResetRequested.Type);

        await fixture.DispatchAsync(Cancellation);
        var message = fixture.Mailbox.Messages.Should().ContainSingle().Which;
        message.Subject.Should().Be("Defina sua senha na InflueConnect");
        message.Recipient.Should().Be(AdminEmail);
        message.Text.Should().Contain("/redefinir-senha?token=pwr_");
    }

    [Fact(DisplayName = nameof(ProvisioningRejectsDuplicatesWithoutASecondSetupEmail))]
    public async Task ProvisioningRejectsDuplicatesWithoutASecondSetupEmail()
    {
        await ProvisionAsync();
        await using var scope = fixture.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IProvisionAdmin>();
        var duplicate = await useCase.ExecuteAsync(new(AdminEmail.ToUpperInvariant(), "Another Name"), Cancellation);
        duplicate.IsSuccess.Should().BeFalse();
        duplicate.Error.Code.Should().Be("ACCOUNTS_EMAIL_ALREADY_REGISTERED");

        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().ContainSingle();
    }

    [Fact(DisplayName = nameof(RequiresPasswordAndStoresOnlyHashedFiveMinuteChallenge))]
    public async Task RequiresPasswordAndStoresOnlyHashedFiveMinuteChallenge()
    {
        await ProvisionAsync();
        using var noPassword = await PostAsync("login", new { email = AdminEmail, password = TestPassword });
        noPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        await SetPasswordAsync();
        var challenge = await LoginAdminAsync();
        challenge.EnrollmentRequired.Should().BeTrue();
        challenge.ExpiresAt.Should().Be(fixture.Clock.GetUtcNow().AddMinutes(5));
        challenge.ChallengeToken.Should().MatchRegex("^mfa_[0-9a-f]{64}$");

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var stored = await db.Set<MfaChallenge>().SingleAsync(Cancellation);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(challenge.ChallengeToken));
        stored.Hash.Should().Be(Convert.ToHexStringLower(hash));
        (await db.Set<RefreshToken>().CountAsync(Cancellation)).Should().Be(0);
    }

    [Fact(DisplayName = nameof(EnrollsAndIssuesAnAdminSessionOnlyOnceUnderConcurrentVerification))]
    public async Task EnrollsAndIssuesAnAdminSessionOnlyOnceUnderConcurrentVerification()
    {
        var challenge = await StartAsync();
        var enrollment = await EnrollAsync(challenge);
        enrollment.OtpauthUri.Should().StartWith("otpauth://totp/InflueConnect:admin-mfa%40example.test?");
        QueryHelpers.ParseQuery(new Uri(enrollment.OtpauthUri).Query)["issuer"].ToString().Should().Be("InflueConnect");
        (await EnrollAsync(challenge)).Should().Be(enrollment);

        var code = Totp(enrollment.Secret, DateTimeOffset.UtcNow);
        var requests = await Task.WhenAll(VerifyAsync(challenge, code), VerifyAsync(challenge, code));
        using var accepted = requests.Single(response => response.IsSuccessStatusCode);
        using var rejected = requests.Single(response => !response.IsSuccessStatusCode);
        await ExpectProblemAsync(rejected, HttpStatusCode.UnprocessableEntity, InvalidChallengeCode);

        var session = (await accepted.Content.ReadFromJsonAsync<SessionOutput>(Cancellation))!;
        using var adminRoute = await GetWithTokenAsync("/api/v1/admin/accounts", session.AccessToken);
        adminRoute.StatusCode.Should().Be(HttpStatusCode.OK);
        var adminAccounts = await adminRoute.Content.ReadFromJsonAsync<AdminAccountPage>(Cancellation);
        adminAccounts!.Data.Should().ContainSingle().Which.Email.Should().Be(AdminEmail);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<AccountCredential>().SingleAsync(Cancellation)).TwoFactorEnabled.Should().BeTrue();
        (await db.Set<RefreshToken>().CountAsync(Cancellation)).Should().Be(1);
    }

    [Fact(DisplayName = nameof(AlreadyEnrolledAdminSignsInWithoutGettingTheAuthenticatorKeyAgain))]
    public async Task AlreadyEnrolledAdminSignsInWithoutGettingTheAuthenticatorKeyAgain()
    {
        var initial = await StartAsync();
        var enrollment = await EnrollAsync(initial);
        using var firstVerify = await VerifyAsync(initial, Totp(enrollment.Secret, DateTimeOffset.UtcNow));
        firstVerify.StatusCode.Should().Be(HttpStatusCode.OK);

        var next = await LoginAdminAsync();
        next.EnrollmentRequired.Should().BeFalse();
        using var repeatEnrollment = await PostAsync("mfa/enroll", new { next.ChallengeToken });
        await ExpectProblemAsync(repeatEnrollment, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_MFA_ALREADY_ENROLLED");

        using var nextVerify = await VerifyAsync(next, Totp(enrollment.Secret, DateTimeOffset.UtcNow));
        nextVerify.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(FifthWrongCodeExhaustsTheChallenge))]
    public async Task FifthWrongCodeExhaustsTheChallenge()
    {
        var challenge = await StartAsync();
        var enrollment = await EnrollAsync(challenge);
        var wrong = WrongCode(enrollment.Secret);

        for (var attempt = 1; attempt < 5; attempt++)
        {
            using var incorrect = await VerifyAsync(challenge, wrong);
            await ExpectProblemAsync(incorrect, HttpStatusCode.Unauthorized, "ACCOUNTS_MFA_CODE_INVALID");
        }

        using var exhausted = await VerifyAsync(challenge, wrong);
        await ExpectProblemAsync(exhausted, HttpStatusCode.UnprocessableEntity, InvalidChallengeCode);
        using var validAfterExhaustion = await VerifyAsync(challenge, Totp(enrollment.Secret, DateTimeOffset.UtcNow));
        await ExpectProblemAsync(validAfterExhaustion, HttpStatusCode.UnprocessableEntity, InvalidChallengeCode);
    }

    [Fact(DisplayName = nameof(TenFailuresAcrossChallengesBlockOnlyThatAdmin))]
    [Trait("EndToEnd", "Accounts - Hardening Access")]
    public async Task TenFailuresAcrossChallengesBlockOnlyThatAdmin()
    {
        var secret = await EnableMfaAsync();
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        var latest = await LoginAdminAsync();
        await FailCodesAsync(latest, secret, 2);

        using var eleventh = await VerifyAsync(latest, WrongCode(secret));
        await ExpectMfaBlockAsync(eleventh, TimeSpan.FromMinutes(15));
        using var otherwiseValid = await VerifyAsync(latest, Totp(secret, DateTimeOffset.UtcNow));
        await ExpectMfaBlockAsync(otherwiseValid, TimeSpan.FromMinutes(15));
        using var login = await PostAsync("login", new { email = AdminEmail, password = TestPassword });
        await ExpectMfaBlockAsync(login, TimeSpan.FromMinutes(15));

        const string idToken = "blocked-admin-google-token";
        fixture.Google.Tokens[idToken] = new("blocked-admin-subject", AdminEmail, "Test Administrator");
        using var google = await PostAsync("google-login", new { idToken });
        await ExpectMfaBlockAsync(google, TimeSpan.FromMinutes(15));

        const string otherAdmin = "another-mfa-admin@example.test";
        await ProvisionAsync(otherAdmin);
        await SetPasswordAsync(otherAdmin);
        await LoginAdminAsync(otherAdmin);
    }

    [Fact(DisplayName = nameof(MfaFailuresAgeOutAndBlockExpiresFifteenMinutesAfterThreshold))]
    [Trait("EndToEnd", "Accounts - Hardening Access")]
    public async Task MfaFailuresAgeOutAndBlockExpiresFifteenMinutesAfterThreshold()
    {
        var secret = await EnableMfaAsync();
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        fixture.Clock.Advance(TimeSpan.FromMinutes(14));
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await FailCodesAsync(await LoginAdminAsync(), secret, 2);
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);

        fixture.Clock.Advance(TimeSpan.FromMinutes(14));
        using var early = await PostAsync("login", new { email = AdminEmail, password = TestPassword });
        await ExpectMfaBlockAsync(early, TimeSpan.FromMinutes(1));
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await LoginAdminAsync();
    }

    [Fact(DisplayName = nameof(ValidMfaCodeClearsFailuresAcrossChallenges))]
    [Trait("EndToEnd", "Accounts - Hardening Access")]
    public async Task ValidMfaCodeClearsFailuresAcrossChallenges()
    {
        var secret = await EnableMfaAsync();
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        var latest = await LoginAdminAsync();
        await FailCodesAsync(latest, secret, 1);
        using var accepted = await VerifyAsync(latest, Totp(secret, DateTimeOffset.UtcNow));
        accepted.StatusCode.Should().Be(HttpStatusCode.OK);

        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        await FailCodesAsync(await LoginAdminAsync(), secret, 4);
        await FailCodesAsync(await LoginAdminAsync(), secret, 1);
        await LoginAdminAsync();
    }

    [Fact(DisplayName = nameof(RejectsBothEnrollmentAndVerificationAtExpiration))]
    public async Task RejectsBothEnrollmentAndVerificationAtExpiration()
    {
        var challenge = await StartAsync();
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        using var enrollment = await PostAsync("mfa/enroll", new { challenge.ChallengeToken });
        await ExpectProblemAsync(enrollment, HttpStatusCode.UnprocessableEntity, InvalidChallengeCode);
        using var verification = await VerifyAsync(challenge, "000001");
        await ExpectProblemAsync(verification, HttpStatusCode.UnprocessableEntity, InvalidChallengeCode);
    }

    [Fact(DisplayName = nameof(NewPasswordLoginReplacesAPendingEnrollment))]
    public async Task NewPasswordLoginReplacesAPendingEnrollment()
    {
        var initial = await StartAsync();
        var first = await EnrollAsync(initial);
        var latest = await LoginAdminAsync();

        using var oldVerification = await VerifyAsync(initial, Totp(first.Secret, DateTimeOffset.UtcNow));
        await ExpectProblemAsync(oldVerification, HttpStatusCode.UnprocessableEntity, InvalidChallengeCode);
        var fresh = await EnrollAsync(latest);
        fresh.Secret.Should().NotBe(first.Secret);
    }

    [Theory(DisplayName = nameof(NonAdminSessionsReceiveTheAccountsForbiddenProblem))]
    [InlineData("advertiser")]
    [InlineData("creator")]
    public async Task NonAdminSessionsReceiveTheAccountsForbiddenProblem(string role)
    {
        const string email = "non-admin@example.test";
        await RegisterAsync(role, email);
        using var response = await PostAsync("login", new { email, password = TestPassword });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = (await response.Content.ReadFromJsonAsync<LoginOutput>(Cancellation))!;
        login.Type.Should().Be("session");
        using var protectedResponse = await GetWithTokenAsync("/api/v1/admin/accounts", login.Session!.AccessToken);
        await ExpectProblemAsync(protectedResponse, HttpStatusCode.Forbidden, "ACCOUNTS_FORBIDDEN");
    }

    [Fact(DisplayName = nameof(PublicRegistrationCannotCreateAnAdmin))]
    public async Task PublicRegistrationCannotCreateAnAdmin()
    {
        using var rejected = await PostRegistrationAsync("admin", AdminEmail);
        await ExpectProblemAsync(rejected, HttpStatusCode.BadRequest, "ACCOUNTS_VALIDATION_ERROR");
    }

    private async Task<MfaChallengeOutput> StartAsync()
    {
        await ProvisionAsync();
        await SetPasswordAsync();
        return await LoginAdminAsync();
    }

    private async Task<string> EnableMfaAsync()
    {
        var challenge = await StartAsync();
        var enrollment = await EnrollAsync(challenge);
        using var accepted = await VerifyAsync(challenge, Totp(enrollment.Secret, DateTimeOffset.UtcNow));
        accepted.StatusCode.Should().Be(HttpStatusCode.OK);
        return enrollment.Secret;
    }

    private async Task FailCodesAsync(MfaChallengeOutput challenge, string secret, int count)
    {
        var wrong = WrongCode(secret);
        for (var attempt = 0; attempt < count; attempt++)
        {
            using var rejected = await VerifyAsync(challenge, wrong);
            await ExpectProblemAsync(rejected, HttpStatusCode.Unauthorized, "ACCOUNTS_MFA_CODE_INVALID");
        }
    }

    private static async Task ExpectMfaBlockAsync(HttpResponseMessage response, TimeSpan retryAfter)
    {
        await ExpectProblemAsync(response, HttpStatusCode.TooManyRequests, "ACCOUNTS_TOO_MANY_ATTEMPTS");
        response.Headers.RetryAfter?.Delta.Should().Be(retryAfter);
    }

    private async Task ProvisionAsync(string email = AdminEmail)
    {
        await using var scope = fixture.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IProvisionAdmin>();
        var result = await useCase.ExecuteAsync(new(email, "Test Administrator"), Cancellation);
        result.IsSuccess.Should().BeTrue();
    }

    private async Task SetPasswordAsync(string email = AdminEmail)
    {
        await fixture.DispatchAsync(Cancellation);
        var mail = fixture.Mailbox.Messages.Single(message => message.Recipient == email);
        var url = new Uri(mail.Text.Split('\n').Last());
        var token = QueryHelpers.ParseQuery(url.Query)["token"].ToString();
        using var reset = await PostAsync("password-resets", new { token, newPassword = TestPassword });
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private async Task<MfaChallengeOutput> LoginAdminAsync(string email = AdminEmail)
    {
        using var response = await PostAsync("login", new { email, password = TestPassword });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = (await response.Content.ReadFromJsonAsync<LoginOutput>(Cancellation))!;
        login.Type.Should().Be("mfaChallenge");
        login.Session.Should().BeNull();
        return login.MfaChallenge!;
    }

    private async Task<MfaEnrollmentOutput> EnrollAsync(MfaChallengeOutput challenge)
    {
        using var response = await PostAsync("mfa/enroll", new { challenge.ChallengeToken });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        return (await response.Content.ReadFromJsonAsync<MfaEnrollmentOutput>(Cancellation))!;
    }

    private Task<HttpResponseMessage> VerifyAsync(MfaChallengeOutput challenge, string code)
        => PostAsync("mfa/verify", new { challenge.ChallengeToken, code });

    private Task<HttpResponseMessage> PostAsync(string path, object request)
        => fixture.Client.PostAsJsonAsync($"{Auth}/{path}", request, Cancellation);

    private async Task RegisterAsync(string role, string email)
    {
        using var response = await PostRegistrationAsync(role, email);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    private async Task<HttpResponseMessage> PostRegistrationAsync(string role, string email)
    {
        await using var scope = fixture.CreateScope();
        var versions = scope.ServiceProvider.GetRequiredService<ITermsVersions>();
        var terms = await versions.GetCurrentAsync(Cancellation);
        return await fixture.Client.PostAsJsonAsync("/api/v1/accounts",
            new { role, name = "Test User", email, password = TestPassword, isAdult = true, acceptedTermsVersion = terms.Version },
            Cancellation);
    }

    private async Task<HttpResponseMessage> GetWithTokenAsync(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await fixture.Client.SendAsync(request, Cancellation);
    }

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        var problem = await response.Content.ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>(Cancellation);
        problem!["code"].GetString().Should().Be(code);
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
