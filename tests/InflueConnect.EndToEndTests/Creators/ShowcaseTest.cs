using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.EndToEndTests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Creators - Showcase")]
public sealed class ShowcaseTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string Path = "/api/v1/showcases/me";
    private const string Password = "Showcase-test-password";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync(Cancellation);
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE creators.showcases, creators.showcase_networks, creators.showcase_niches, creators.showcase_packages", Cancellation);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = nameof(CreatesACompleteEmptyDraftAndReturnsItsLocation))]
    public async Task CreatesACompleteEmptyDraftAndReturnsItsLocation()
    {
        var email = await RegisterAsync();
        var session = await SignInAsync(email);

        using var created = await SendAsync(HttpMethod.Post, session.AccessToken);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var location = created.Headers.Location!;
        (location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString).Should().Be(Path);

        var draft = await ReadAsync(created);
        draft.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo([
            "id", "status", "publicName", "bio", "photo", "networks", "size", "followersInRange", "baseCity",
            "niches", "mainNicheId", "packages", "mediaKit", "missing", "createdAt", "updatedAt", "publishedAt"
        ]);
        draft.GetProperty("id").GetGuid().Should().NotBeEmpty();
        draft.GetProperty("status").GetString().Should().Be("draft");
        foreach (var field in new[] { "publicName", "bio", "photo", "size", "baseCity", "mainNicheId", "publishedAt" })
        {
            draft.GetProperty(field).ValueKind.Should().Be(JsonValueKind.Null, "the draft field {0} is unset", field);
        }
        foreach (var field in new[] { "networks", "niches", "packages" })
        {
            draft.GetProperty(field).GetArrayLength().Should().Be(0);
        }

        draft.GetProperty("followersInRange").GetBoolean().Should().BeFalse();
        var mediaKit = draft.GetProperty("mediaKit");
        mediaKit.GetProperty("works").GetArrayLength().Should().Be(0);
        mediaKit.GetProperty("audience").ValueKind.Should().Be(JsonValueKind.Null);
        draft.GetProperty("missing").EnumerateArray().Select(item => item.GetString())
            .Should().Equal("publicName", "photo", "bio", "network", "baseCity", "mainNiche", "activePackage");
        draft.GetProperty("createdAt").GetDateTimeOffset().Should().Be(fixture.Clock.GetUtcNow());
        draft.GetProperty("updatedAt").GetDateTimeOffset().Should().Be(fixture.Clock.GetUtcNow());

        JsonElement.DeepEquals(await ReadShowcaseAsync(session.AccessToken), draft).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(ReturnsNotFoundBeforeStarting))]
    public async Task ReturnsNotFoundBeforeStarting()
    {
        var session = await SignInAsync(await RegisterAsync());
        using var response = await SendAsync(HttpMethod.Get, session.AccessToken);
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");
    }

    [Fact(DisplayName = nameof(StartingAgainLeavesTheOriginalDraftIntact))]
    public async Task StartingAgainLeavesTheOriginalDraftIntact()
    {
        var session = await SignInAsync(await RegisterAsync());
        var draft = await StartAsync(session.AccessToken);
        fixture.Clock.Advance(TimeSpan.FromSeconds(1));

        using var repeated = await SendAsync(HttpMethod.Post, session.AccessToken);
        await AssertProblemAsync(repeated, HttpStatusCode.Conflict, "CREATORS_SHOWCASE_ALREADY_EXISTS");
        JsonElement.DeepEquals(await ReadShowcaseAsync(session.AccessToken), draft).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(ConcurrentStartsPersistExactlyOneDraft))]
    public async Task ConcurrentStartsPersistExactlyOneDraft()
    {
        var session = await SignInAsync(await RegisterAsync());
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = StartWhenReleasedAsync();
        var second = StartWhenReleasedAsync();

        gate.SetResult();
        var responses = await Task.WhenAll(first, second);
        responses.Select(response => response.StatusCode).Should().BeEquivalentTo(
            [HttpStatusCode.Created, HttpStatusCode.Conflict]);
        using var created = responses.Single(response => response.StatusCode == HttpStatusCode.Created);
        using var conflict = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict, "CREATORS_SHOWCASE_ALREADY_EXISTS");

        var draft = await ReadAsync(created);
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        var rows = await db.Set<Showcase>().AsNoTracking().Select(showcase => showcase.Id).ToListAsync(Cancellation);
        rows.Should().Equal(draft.GetProperty("id").GetGuid());

        async Task<HttpResponseMessage> StartWhenReleasedAsync()
        {
            await gate.Task.WaitAsync(Cancellation);
            return await SendAsync(HttpMethod.Post, session.AccessToken);
        }
    }

    [Theory(DisplayName = nameof(RejectsMissingOrInvalidAuthentication))]
    [InlineData(null)]
    [InlineData("not-a-valid-token")]
    public Task RejectsMissingOrInvalidAuthentication(string? token)
        => AssertAccessBlockedAsync(token, HttpStatusCode.Unauthorized, "CREATORS_UNAUTHENTICATED");

    [Theory(DisplayName = nameof(RejectsNonCreatorAccounts))]
    [InlineData("advertiser")]
    [InlineData("admin")]
    public async Task RejectsNonCreatorAccounts(string role)
    {
        var token = role == "admin"
            ? await ProvisionAdminAsync()
            : (await SignInAsync(await RegisterAsync(role))).AccessToken;
        await AssertAccessBlockedAsync(token, HttpStatusCode.Forbidden, "CREATORS_FORBIDDEN");
    }

    [Fact(DisplayName = nameof(SuspensionBlocksAccessAndReactivationPreservesTheDraft))]
    public async Task SuspensionBlocksAccessAndReactivationPreservesTheDraft()
    {
        var email = await RegisterAsync();
        var session = await SignInAsync(email);
        var draft = await StartAsync(session.AccessToken);
        var admin = await ProvisionAdminAsync();

        using var current = await SendAsync(HttpMethod.Get, session.AccessToken, "/api/v1/accounts/me");
        current.StatusCode.Should().Be(HttpStatusCode.OK);
        var accountId = (await ReadAsync(current)).GetProperty("id").GetGuid();
        await ChangeAccountStatusAsync(admin, accountId, "suspend");
        await AssertAccessBlockedAsync(session.AccessToken, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");

        await ChangeAccountStatusAsync(admin, accountId, "reactivate");
        var newSession = await SignInAsync(email);
        JsonElement.DeepEquals(await ReadShowcaseAsync(newSession.AccessToken), draft).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(BlocksAnExistingTokenWhenCurrentTermsAreNoLongerAccepted))]
    public async Task BlocksAnExistingTokenWhenCurrentTermsAreNoLongerAccepted()
    {
        var email = await RegisterAsync();
        var session = await SignInAsync(email);

        await using var scope = fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
        var accountId = await repository.FindIdByEmailAsync(email, Cancellation);
        accountId.Should().NotBeNull();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM accounts.terms_acceptances WHERE account_id = {accountId}", Cancellation);

        await AssertAccessBlockedAsync(session.AccessToken, HttpStatusCode.Forbidden, "ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED");
    }

    [Fact(DisplayName = nameof(EachTokenCanOnlySeeAndStartItsOwnShowcase))]
    public async Task EachTokenCanOnlySeeAndStartItsOwnShowcase()
    {
        var alice = await SignInAsync(await RegisterAsync());
        var beatriz = await SignInAsync(await RegisterAsync());
        var aliceDraft = await StartAsync(alice.AccessToken);

        using var missing = await SendAsync(HttpMethod.Get, beatriz.AccessToken);
        await AssertProblemAsync(missing, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");

        var beatrizDraft = await StartAsync(beatriz.AccessToken);
        beatrizDraft.GetProperty("id").GetGuid().Should().NotBe(aliceDraft.GetProperty("id").GetGuid());
        JsonElement.DeepEquals(await ReadShowcaseAsync(alice.AccessToken), aliceDraft).Should().BeTrue();
        JsonElement.DeepEquals(await ReadShowcaseAsync(beatriz.AccessToken), beatrizDraft).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(ResumesTheSameDraftInANewSession))]
    public async Task ResumesTheSameDraftInANewSession()
    {
        var email = await RegisterAsync();
        var session = await SignInAsync(email);
        var draft = await StartAsync(session.AccessToken);
        using var logout = await SendAsync(HttpMethod.Post, session.AccessToken, "/api/v1/auth/logout",
            JsonContent.Create(new { session.RefreshToken }));
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var nextSession = await SignInAsync(email);
        nextSession.RefreshToken.Should().NotBe(session.RefreshToken);
        JsonElement.DeepEquals(await ReadShowcaseAsync(nextSession.AccessToken), draft).Should().BeTrue();
    }

    private async Task<string> RegisterAsync(string role = "creator")
    {
        var email = $"showcase-{Guid.CreateVersion7():N}@example.test";
        using var response = await fixture.Client.PostAsJsonAsync("/api/v1/accounts",
            new { email, password = Password, role, name = "Conta de teste", isAdult = true, acceptedTermsVersion = "2026-12-01" },
            Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return email;
    }

    private async Task<SessionOutput> SignInAsync(string email)
    {
        using var response = await fixture.Client.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password = Password }, Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<LoginOutput>(Cancellation))!.Session!;
    }

    private async Task<string> ProvisionAdminAsync()
    {
        const string email = "showcase-admin@example.test";
        await using var scope = fixture.CreateScope();
        var provider = scope.ServiceProvider;
        var result = await provider.GetRequiredService<IProvisionAdmin>().ExecuteAsync(new(email, "Admin Showcase"), Cancellation);
        result.IsSuccess.Should().BeTrue();
        var id = (await provider.GetRequiredService<IAccountRepository>().FindIdByEmailAsync(email, Cancellation))!.Value;
        return provider.GetRequiredService<IAccessTokenIssuer>()
            .Issue(id, "admin", fixture.Clock.GetUtcNow().AddMinutes(15), sessionVersion: null);
    }

    private async Task ChangeAccountStatusAsync(string admin, Guid accountId, string action)
    {
        using var response = await SendAsync(HttpMethod.Post, admin, $"/api/v1/admin/accounts/{accountId}/{action}",
            JsonContent.Create(new { reason = "Teste de acesso à vitrine." }));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<JsonElement> StartAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Post, token);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return await ReadAsync(response);
    }

    private async Task<JsonElement> ReadShowcaseAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Get, token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private async Task AssertAccessBlockedAsync(string? token, HttpStatusCode status, string code)
    {
        using var read = await SendAsync(HttpMethod.Get, token);
        using var start = await SendAsync(HttpMethod.Post, token);
        await AssertProblemAsync(read, status, code);
        await AssertProblemAsync(start, status, code);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await ReadAsync(response);
        problem.GetProperty("status").GetInt32().Should().Be((int)status);
        problem.GetProperty("code").GetString().Should().Be(code);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    private static Task<JsonElement> ReadAsync(HttpResponseMessage response)
        => response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string? token, string path = Path, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await fixture.Client.SendAsync(request, Cancellation);
    }
}
