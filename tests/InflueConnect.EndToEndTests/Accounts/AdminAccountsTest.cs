using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - AdminAccounts")]
public sealed class AdminAccountsTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string AdminPath = "/api/v1/admin/accounts";
    private const string LoginPath = "/api/v1/auth/login";
    private const string AccountPath = "/api/v1/accounts/me";
    private const string Password = "admin-accounts-test-password";
    private const string Reason = "Violação dos termos de uso.";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = nameof(ListsAndPaginatesWithCombinedCaseInsensitiveFilters))]
    public async Task ListsAndPaginatesWithCombinedCaseInsensitiveFilters()
    {
        var admin = await ProvisionAdminAsync();
        var first = await RegisterAsync("creator", "studio-one@example.test");
        fixture.Clock.Advance(TimeSpan.FromSeconds(1));
        var second = await RegisterAsync("creator", "studio-two@example.test");
        await RegisterAsync("advertiser", "studio-shop@example.test");
        await RegisterAsync("creator", "other@example.test");
        var suspended = await RegisterAsync("creator", "studio-suspended@example.test");
        using var suspension = await ChangeAsync(suspended, "suspend", admin.Token);
        suspension.StatusCode.Should().Be(HttpStatusCode.OK);

        const string filters = "?role=creator&status=active&email=STUDiO-&_size=1";
        using var pageOne = await SendAsync(AdminPath + filters + "&_page=1", admin.Token);
        pageOne.Headers.CacheControl!.NoStore.Should().BeTrue();
        var firstResult = await ReadAsync<AdminAccountPage>(pageOne);
        firstResult.Pagination.Should().Be(new AdminAccountPagination(1, 1, 2, 2));
        firstResult.Data.Should().ContainSingle().Which.Id.Should().Be(second);

        using var pageTwo = await SendAsync(AdminPath + filters + "&_page=2", admin.Token);
        var secondResult = await ReadAsync<AdminAccountPage>(pageTwo);
        secondResult.Pagination.Should().Be(new AdminAccountPagination(2, 1, 2, 2));
        secondResult.Data.Should().ContainSingle().Which.Id.Should().Be(first);

        using var suspendedOnly = await SendAsync(AdminPath + "?status=suspended", admin.Token);
        var suspendedResult = await ReadAsync<AdminAccountPage>(suspendedOnly);
        suspendedResult.Pagination.Should().Be(new AdminAccountPagination(1, 10, 1, 1));
        suspendedResult.Data.Should().ContainSingle().Which.Id.Should().Be(suspended);

        using var literalSearch = await SendAsync(AdminPath + "?email=%25", admin.Token);
        (await ReadAsync<AdminAccountPage>(literalSearch)).Data.Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(ReturnsTheAccountDetailWithCredentialMethodsAndTerms))]
    public async Task ReturnsTheAccountDetailWithCredentialMethodsAndTerms()
    {
        var admin = await ProvisionAdminAsync();
        var id = await RegisterAsync("advertiser", "account-detail@example.test");
        using var response = await SendAsync($"{AdminPath}/{id}", admin.Token);
        var detail = await ReadAsync<AdminAccountDetail>(response);
        detail.Id.Should().Be(id);
        detail.Name.Should().Be("Test Account");
        detail.Role.Should().Be("advertiser");
        detail.Email.Should().Be("account-detail@example.test");
        detail.Status.Should().Be("active");
        detail.EmailConfirmed.Should().BeFalse();
        detail.LoginMethods.Should().Equal("password");
        detail.CreatedAt.Should().Be(fixture.Clock.GetUtcNow());
        detail.Terms.UpToDate.Should().BeTrue();
        detail.Terms.AcceptedVersion.Should().Be(detail.Terms.CurrentVersion);
        detail.Terms.AcceptedAt.Should().Be(fixture.Clock.GetUtcNow());
        detail.AdminActions.Should().BeEmpty();

        using var adminResponse = await SendAsync($"{AdminPath}/{admin.Id}", admin.Token);
        var adminDetail = await ReadAsync<AdminAccountDetail>(adminResponse);
        adminDetail.LoginMethods.Should().BeEmpty();
        adminDetail.EmailConfirmed.Should().BeTrue();
    }

    [Fact(DisplayName = nameof(SuspendsImmediatelyRevokesEveryRefreshTokenAndQueuesTheNotice))]
    public async Task SuspendsImmediatelyRevokesEveryRefreshTokenAndQueuesTheNotice()
    {
        var admin = await ProvisionAdminAsync();
        const string email = "suspension@example.test";
        var id = await RegisterAsync("creator", email);
        var firstSession = await SignInAsync(email);
        var secondSession = await SignInAsync(email);
        var now = fixture.Clock.GetUtcNow();
        using var response = await ChangeAsync(id, "suspend", admin.Token, new { reason = $"  {Reason}  " });
        var detail = await ReadAsync<AdminAccountDetail>(response);
        detail.Status.Should().Be("suspended");
        detail.AdminActions.Should().Equal(new AdminActionEntry("suspend", Reason, admin.Id, now));

        using var protectedRequest = await SendAsync(AccountPath, firstSession.AccessToken);
        await ExpectProblemAsync(protectedRequest, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");
        using var newLogin = await fixture.Client.PostAsJsonAsync(LoginPath, new { email, password = Password }, Cancellation);
        await ExpectProblemAsync(newLogin, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");
        await ExpectRevokedRefreshAsync(firstSession);
        await ExpectRevokedRefreshAsync(secondSession);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var tokens = await db.Set<RefreshToken>().Where(token => token.AccountId == id).ToListAsync(Cancellation);
        tokens.Should().HaveCount(2).And.OnlyContain(token => token.RevokedAt == now);
        var message = await db.OutboxMessages.SingleAsync(message => message.Type == AccountSuspended.Type, Cancellation);
        using var payload = JsonDocument.Parse(message.Payload);
        payload.RootElement.EnumerateObject().Select(property => property.Name).Should()
            .BeEquivalentTo("accountId", "eventId", "occurredOn");
        payload.RootElement.GetProperty("accountId").GetGuid().Should().Be(id);

        await fixture.DispatchAsync(Cancellation);
        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().ContainSingle(mail => mail.EventId == message.Id)
            .Which.Should().Match<AccountEmail>(mail => mail.Recipient == email && mail.Subject == "Sua conta foi suspensa");
    }

    [Fact(DisplayName = nameof(SuspendingAdminConsumesPendingChallengeEvenAfterReactivation))]
    [Trait("EndToEnd", "Accounts - Hardening Access")]
    public async Task SuspendingAdminConsumesPendingChallengeEvenAfterReactivation()
    {
        var actor = await ProvisionAdminAsync();
        const string email = "suspended-admin@example.test";
        var target = await ProvisionAdminAsync(email);
        await using var scope = fixture.CreateScope();
        var credentials = scope.ServiceProvider.GetRequiredService<IPasswordCredentials>();
        (await credentials.TrySetPasswordAsync(target.Id, Password, Cancellation)).Should().BeTrue();

        using var login = await fixture.Client.PostAsJsonAsync(LoginPath, new { email, password = Password }, Cancellation);
        var challenge = (await ReadAsync<LoginOutput>(login)).MfaChallenge!;
        using var suspended = await ChangeAsync(target.Id, "suspend", actor.Token);
        suspended.StatusCode.Should().Be(HttpStatusCode.OK);
        var input = new { challenge.ChallengeToken, code = "123456" };
        using var verification = await fixture.Client.PostAsJsonAsync("/api/v1/auth/mfa/verify", input, Cancellation);
        await ExpectProblemAsync(verification, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED");

        using var reactivated = await ChangeAsync(target.Id, "reactivate", actor.Token);
        reactivated.StatusCode.Should().Be(HttpStatusCode.OK);
        using var stale = await fixture.Client.PostAsJsonAsync("/api/v1/auth/mfa/verify", input, Cancellation);
        await ExpectProblemAsync(stale, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED");
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<RefreshToken>().AnyAsync(token => token.AccountId == target.Id, Cancellation)).Should().BeFalse();
    }

    [Fact(DisplayName = nameof(ReactivatesWithANewSessionAndReturnsTheHistoryNewestFirst))]
    public async Task ReactivatesWithANewSessionAndReturnsTheHistoryNewestFirst()
    {
        var admin = await ProvisionAdminAsync();
        const string email = "reactivation@example.test";
        var id = await RegisterAsync("creator", email);
        var previous = await SignInAsync(email);
        using var suspended = await ChangeAsync(id, "suspend", admin.Token);
        suspended.StatusCode.Should().Be(HttpStatusCode.OK);

        const string reason = "Contestação aceita após análise.";
        using var response = await ChangeAsync(id, "reactivate", admin.Token, new { reason });
        var detail = await ReadAsync<AdminAccountDetail>(response);
        detail.Status.Should().Be("active");
        detail.AdminActions.Should().Equal(
            new AdminActionEntry("reactivate", reason, admin.Id, fixture.Clock.GetUtcNow()),
            new AdminActionEntry("suspend", Reason, admin.Id, fixture.Clock.GetUtcNow()));

        using var fetched = await SendAsync($"{AdminPath}/{id}", admin.Token);
        (await ReadAsync<AdminAccountDetail>(fetched)).AdminActions.Should().Equal(detail.AdminActions);
        using var priorAccess = await SendAsync(AccountPath, previous.AccessToken);
        await ExpectProblemAsync(priorAccess, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");
        await ExpectRevokedRefreshAsync(previous);
        var current = await SignInAsync(email);
        using var newAccess = await SendAsync(AccountPath, current.AccessToken);
        newAccess.StatusCode.Should().Be(HttpStatusCode.OK);
        using var renew = await fixture.Client.PostAsJsonAsync("/api/v1/auth/refresh", new { current.RefreshToken }, Cancellation);
        renew.StatusCode.Should().Be(HttpStatusCode.OK);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var message = await db.OutboxMessages.SingleAsync(message => message.Type == AccountReactivated.Type, Cancellation);
        using var payload = JsonDocument.Parse(message.Payload);
        payload.RootElement.EnumerateObject().Select(property => property.Name).Should()
            .BeEquivalentTo("accountId", "eventId", "occurredOn");
        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().ContainSingle(mail => mail.EventId == message.Id)
            .Which.Should().Match<AccountEmail>(mail => mail.Recipient == email && mail.Subject == "Sua conta foi reativada");
    }

    [Theory(DisplayName = nameof(RejectsMissingOrBlankReason))]
    [InlineData("suspend", null)]
    [InlineData("reactivate", "    ")]
    public async Task RejectsMissingOrBlankReason(string action, string? reason)
    {
        var admin = await ProvisionAdminAsync();
        var id = await RegisterAsync("creator", "no-reason@example.test");
        using var response = await ChangeAsync(id, action, admin.Token, new { reason });
        await ExpectProblemAsync(response, HttpStatusCode.BadRequest, "ACCOUNTS_VALIDATION_ERROR");
        using var detail = await SendAsync($"{AdminPath}/{id}", admin.Token);
        (await ReadAsync<AdminAccountDetail>(detail)).AdminActions.Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(RejectsSelfSuspension))]
    public async Task RejectsSelfSuspension()
    {
        var admin = await ProvisionAdminAsync();
        using var response = await ChangeAsync(admin.Id, "suspend", admin.Token);
        await ExpectProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_CANNOT_SUSPEND_SELF");
        using var detail = await SendAsync($"{AdminPath}/{admin.Id}", admin.Token);
        (await ReadAsync<AdminAccountDetail>(detail)).Status.Should().Be("active");
    }

    [Fact(DisplayName = nameof(SerializesConcurrentSuspensionsAndRecordsASingleAction))]
    public async Task SerializesConcurrentSuspensionsAndRecordsASingleAction()
    {
        var admin = await ProvisionAdminAsync();
        var id = await RegisterAsync("creator", "single-suspension@example.test");
        var responses = await Task.WhenAll(ChangeAsync(id, "suspend", admin.Token), ChangeAsync(id, "suspend", admin.Token));
        using var success = responses.Single(response => response.StatusCode == HttpStatusCode.OK);
        using var denied = responses.Single(response => response.StatusCode == HttpStatusCode.UnprocessableEntity);
        await ExpectProblemAsync(denied, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_ALREADY_SUSPENDED");
        (await ReadAsync<AdminAccountDetail>(success)).AdminActions.Should().ContainSingle();

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.OutboxMessages.CountAsync(message => message.Type == AccountSuspended.Type, Cancellation)).Should().Be(1);
    }

    [Fact(DisplayName = nameof(RejectsReactivatingAnActiveAccount))]
    public async Task RejectsReactivatingAnActiveAccount()
    {
        var admin = await ProvisionAdminAsync();
        var id = await RegisterAsync("creator", "already-active@example.test");
        using var response = await ChangeAsync(id, "reactivate", admin.Token);
        await ExpectProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_NOT_SUSPENDED");
    }

    [Fact(DisplayName = nameof(RejectsInvalidPaginationAndReturnsNotFoundForUnknownAccounts))]
    public async Task RejectsInvalidPaginationAndReturnsNotFoundForUnknownAccounts()
    {
        var admin = await ProvisionAdminAsync();
        using var invalid = await SendAsync(AdminPath + "?_page=0&_size=101", admin.Token);
        await ExpectProblemAsync(invalid, HttpStatusCode.BadRequest, "ACCOUNTS_VALIDATION_ERROR");
        var unknown = Guid.CreateVersion7();
        using var detail = await SendAsync($"{AdminPath}/{unknown}", admin.Token);
        await ExpectProblemAsync(detail, HttpStatusCode.NotFound, "ACCOUNTS_NOT_FOUND");
        using var suspend = await ChangeAsync(unknown, "suspend", admin.Token);
        await ExpectProblemAsync(suspend, HttpStatusCode.NotFound, "ACCOUNTS_NOT_FOUND");
        using var reactivate = await ChangeAsync(unknown, "reactivate", admin.Token);
        await ExpectProblemAsync(reactivate, HttpStatusCode.NotFound, "ACCOUNTS_NOT_FOUND");
    }

    [Fact(DisplayName = nameof(ReturnsTheSameNotFoundProblemForMalformedAndUnknownAccountIds))]
    [Trait("EndToEnd", "Accounts - Hardening Robustness")]
    public async Task ReturnsTheSameNotFoundProblemForMalformedAndUnknownAccountIds()
    {
        var admin = await ProvisionAdminAsync();
        using var malformed = await SendAsync($"{AdminPath}/nao-e-uuid", admin.Token);
        using var missing = await SendAsync($"{AdminPath}/{Guid.CreateVersion7()}", admin.Token);
        foreach (var response in new[] { malformed, missing })
        {
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Cancellation));
            var details = problem.RootElement;
            details.GetProperty("status").GetInt32().Should().Be(404);
            details.GetProperty("type").GetString().Should().Be("/problems/not-found");
            details.GetProperty("code").GetString().Should().Be("ACCOUNTS_NOT_FOUND");
            details.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
            response.Headers.CacheControl?.NoStore.Should().BeTrue();
        }
    }

    [Fact(DisplayName = nameof(RequiresAdminAuthorizationForReadsAndWrites))]
    public async Task RequiresAdminAuthorizationForReadsAndWrites()
    {
        const string email = "non-admin@example.test";
        var id = await RegisterAsync("creator", email);
        var session = await SignInAsync(email);
        using var anonymous = await fixture.Client.GetAsync(AdminPath, Cancellation);
        await ExpectProblemAsync(anonymous, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");
        using var list = await SendAsync(AdminPath, session.AccessToken);
        await ExpectProblemAsync(list, HttpStatusCode.Forbidden, "ACCOUNTS_FORBIDDEN");
        using var detail = await SendAsync($"{AdminPath}/{id}", session.AccessToken);
        await ExpectProblemAsync(detail, HttpStatusCode.Forbidden, "ACCOUNTS_FORBIDDEN");
        using var suspend = await ChangeAsync(id, "suspend", session.AccessToken);
        await ExpectProblemAsync(suspend, HttpStatusCode.Forbidden, "ACCOUNTS_FORBIDDEN");
        using var reactivate = await ChangeAsync(id, "reactivate", session.AccessToken);
        await ExpectProblemAsync(reactivate, HttpStatusCode.Forbidden, "ACCOUNTS_FORBIDDEN");
    }

    private async Task<(Guid Id, string Token)> ProvisionAdminAsync(string email = "admin-accounts@example.test")
    {
        await using var scope = fixture.CreateScope();
        var provider = scope.ServiceProvider;
        var result = await provider.GetRequiredService<IProvisionAdmin>()
            .ExecuteAsync(new(email, "Admin Accounts"), Cancellation);
        result.IsSuccess.Should().BeTrue();
        var id = (await provider.GetRequiredService<IAccountRepository>().FindIdByEmailAsync(email, Cancellation))!.Value;
        var token = provider.GetRequiredService<IAccessTokenIssuer>()
            .Issue(id, "admin", fixture.Clock.GetUtcNow().AddMinutes(15), sessionVersion: null);
        return (id, token);
    }

    private async Task<Guid> RegisterAsync(string role, string email)
    {
        await using var scope = fixture.CreateScope();
        var terms = await scope.ServiceProvider.GetRequiredService<ITermsVersions>().GetCurrentAsync(Cancellation);
        using var response = await fixture.Client.PostAsJsonAsync("/api/v1/accounts",
            new { role, name = "Test Account", email, password = Password, isAdult = true, acceptedTermsVersion = terms.Version },
            Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await scope.ServiceProvider.GetRequiredService<IAccountRepository>()
            .FindIdByEmailAsync(email, Cancellation))!.Value;
    }

    private async Task<SessionOutput> SignInAsync(string email)
    {
        using var response = await fixture.Client.PostAsJsonAsync(LoginPath, new { email, password = Password }, Cancellation);
        return (await ReadAsync<LoginOutput>(response)).Session!;
    }

    private async Task ExpectRevokedRefreshAsync(SessionOutput session)
    {
        using var response = await fixture.Client.PostAsJsonAsync("/api/v1/auth/refresh", new { session.RefreshToken }, Cancellation);
        await ExpectProblemAsync(response, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
    }

    private Task<HttpResponseMessage> ChangeAsync(Guid id, string action, string token, object? request = null)
        => SendAsync($"{AdminPath}/{id}/{action}", token, request ?? new { reason = Reason });

    private async Task<HttpResponseMessage> SendAsync(string path, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(body is null ? HttpMethod.Get : HttpMethod.Post, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return await fixture.Client.SendAsync(request, Cancellation);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.OK, "the response was {0}", raw);
        return JsonSerializer.Deserialize<T>(raw, JsonSerializerOptions.Web)!;
    }

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var raw = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.Should().Be(status, "the response was {0}", raw);
        using var problem = JsonDocument.Parse(raw);
        problem.RootElement.GetProperty("code").GetString().Should().Be(code);
    }
}
