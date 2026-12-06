using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - Terms")]
public sealed class TermsTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string AccountPath = "/api/v1/accounts/me";
    private const string AcceptPath = $"{AccountPath}/terms-acceptances";
    private const string ResendPath = $"{AccountPath}/email-confirmation-requests";
    private const string PreviousVersion = "2026-12-01";
    private const string PublishedVersion = "2026-12-06-teste";
    private const string Password = "Terms-test-password";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync(Cancellation);
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM accounts.terms_versions WHERE version = {PublishedVersion};
            UPDATE accounts.terms_versions SET is_current = true WHERE version = {PreviousVersion};
            """, Cancellation);
    }

    [Fact(DisplayName = nameof(BlocksAnExistingTokenAsSoonAsNewTermsArePublished))]
    public async Task BlocksAnExistingTokenAsSoonAsNewTermsArePublished()
    {
        var session = await RegisterAndSignInAsync();
        using var before = await SendAsync(HttpMethod.Post, ResendPath, session);
        before.StatusCode.Should().Be(HttpStatusCode.Accepted);

        await PublishNewTermsAsync();

        using var blocked = await SendAsync(HttpMethod.Post, ResendPath, session);
        await ExpectProblemAsync(blocked, HttpStatusCode.Forbidden, "ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED");
        using var current = await fixture.Client.GetAsync("/api/v1/terms/current", Cancellation);
        current.StatusCode.Should().Be(HttpStatusCode.OK);
        var terms = await ReadAsync(current);
        terms.GetProperty("version").GetString().Should().Be(PublishedVersion);
        new Uri(terms.GetProperty("url").GetString()!).AbsolutePath.Should().Be($"/termos/{PublishedVersion}");
    }

    [Fact(DisplayName = nameof(CurrentAccountReportsTheAcceptedAndPublishedTerms))]
    public async Task CurrentAccountReportsTheAcceptedAndPublishedTerms()
    {
        var session = await RegisterAndSignInAsync();
        await PublishNewTermsAsync();

        var terms = (await CurrentAccountAsync(session)).GetProperty("terms");
        terms.GetProperty("acceptedVersion").GetString().Should().Be(PreviousVersion);
        terms.GetProperty("currentVersion").GetString().Should().Be(PublishedVersion);
        terms.GetProperty("upToDate").GetBoolean().Should().BeFalse();
    }

    [Fact(DisplayName = nameof(AcceptingPublishedTermsRecordsTheEventAndRestoresAccess))]
    public async Task AcceptingPublishedTermsRecordsTheEventAndRestoresAccess()
    {
        var session = await RegisterAndSignInAsync();
        await PublishNewTermsAsync();

        using var acceptance = await AcceptAsync(session, PublishedVersion);
        acceptance.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await acceptance.Content.ReadAsByteArrayAsync(Cancellation)).Should().BeEmpty();

        using var allowed = await SendAsync(HttpMethod.Post, ResendPath, session);
        allowed.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var account = await CurrentAccountAsync(session);
        var terms = account.GetProperty("terms");
        terms.GetProperty("acceptedVersion").GetString().Should().Be(PublishedVersion);
        terms.GetProperty("acceptedAt").GetDateTimeOffset().Should().Be(fixture.Clock.GetUtcNow());
        terms.GetProperty("upToDate").GetBoolean().Should().BeTrue();

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var versions = await db.Set<TermsAcceptance>().OrderBy(item => item.AcceptedAt).Select(item => item.Version)
            .ToListAsync(Cancellation);
        versions.Should().Equal(PreviousVersion, PublishedVersion);
        var message = await db.OutboxMessages.SingleAsync(item => item.Type == TermsAccepted.Type, Cancellation);
        using var payload = JsonDocument.Parse(message.Payload);
        payload.RootElement.GetProperty("accountId").GetGuid().Should().Be(account.GetProperty("id").GetGuid());
        payload.RootElement.GetProperty("version").GetString().Should().Be(PublishedVersion);
        payload.RootElement.EnumerateObject().Select(property => property.Name)
            .Should().BeEquivalentTo(["accountId", "version", "eventId", "occurredOn"]);
        scope.ServiceProvider.GetRequiredService<IntegrationEventRegistry>().Resolve(TermsAccepted.Type)
            .Should().Be(typeof(TermsAccepted));
        await fixture.DispatchAsync(Cancellation);
        var processed = await db.OutboxMessages.AsNoTracking().SingleAsync(item => item.Id == message.Id, Cancellation);
        processed.ProcessedOn.Should().NotBeNull();
    }

    [Fact(DisplayName = nameof(RejectsAPreviousVersionAndKeepsTheAccountBlocked))]
    public async Task RejectsAPreviousVersionAndKeepsTheAccountBlocked()
    {
        var session = await RegisterAndSignInAsync();
        await PublishNewTermsAsync();

        using var outdated = await AcceptAsync(session, PreviousVersion);
        await ExpectProblemAsync(outdated, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TERMS_VERSION_OUTDATED");

        using var blocked = await SendAsync(HttpMethod.Post, ResendPath, session);
        await ExpectProblemAsync(blocked, HttpStatusCode.Forbidden, "ACCOUNTS_TERMS_ACCEPTANCE_REQUIRED");
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.OutboxMessages.AnyAsync(item => item.Type == TermsAccepted.Type, Cancellation)).Should().BeFalse();
    }

    [Fact(DisplayName = nameof(LogoutRevokesRefreshWhileTermsArePending))]
    public async Task LogoutRevokesRefreshWhileTermsArePending()
    {
        var session = await RegisterAndSignInAsync();
        await PublishNewTermsAsync();

        var body = new { refreshToken = session.RefreshToken };
        using var logout = await SendAsync(HttpMethod.Post, "/api/v1/auth/logout", session, body);
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var refresh = await fixture.Client.PostAsJsonAsync("/api/v1/auth/refresh", body, Cancellation);
        await ExpectProblemAsync(refresh, HttpStatusCode.Unauthorized, "ACCOUNTS_REFRESH_TOKEN_INVALID");
    }

    [Fact(DisplayName = nameof(ConcurrentAcceptancesRecordOneEventAndOneAcceptance))]
    public async Task ConcurrentAcceptancesRecordOneEventAndOneAcceptance()
    {
        var session = await RegisterAndSignInAsync();
        await PublishNewTermsAsync();

        var firstRequest = AcceptAsync(session, PublishedVersion);
        using var second = await AcceptAsync(session, PublishedVersion);
        using var first = await firstRequest;
        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<TermsAcceptance>().CountAsync(item => item.Version == PublishedVersion, Cancellation)).Should().Be(1);
        (await db.OutboxMessages.CountAsync(item => item.Type == TermsAccepted.Type, Cancellation)).Should().Be(1);
    }

    private async Task PublishNewTermsAsync()
    {
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        using var script = typeof(TermsTest).Assembly.GetManifestResourceStream(
            "InflueConnect.EndToEndTests.Accounts.Migrations.PublishTestTerms.sql")!;
        using var reader = new StreamReader(script);
        await db.Database.ExecuteSqlRawAsync(await reader.ReadToEndAsync(Cancellation), Cancellation);
    }

    private async Task<Session> RegisterAndSignInAsync()
    {
        var email = $"{Guid.CreateVersion7():N}@example.test";
        using var registration = await fixture.Client.PostAsJsonAsync("/api/v1/accounts", new
        {
            email, role = "creator", password = Password, name = "Conta de teste", isAdult = true,
            acceptedTermsVersion = PreviousVersion
        }, Cancellation);
        registration.StatusCode.Should().Be(HttpStatusCode.Accepted);
        fixture.Clock.Advance(TimeSpan.FromDays(1));
        using var login = await fixture.Client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = Password }, Cancellation);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var session = (await ReadAsync(login)).GetProperty("session");
        return new(session.GetProperty("accessToken").GetString()!, session.GetProperty("refreshToken").GetString()!);
    }

    private Task<HttpResponseMessage> AcceptAsync(Session session, string version)
        => SendAsync(HttpMethod.Post, AcceptPath, session, new { version });

    private async Task<JsonElement> CurrentAccountAsync(Session session)
    {
        using var response = await SendAsync(HttpMethod.Get, AccountPath, session);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, Session session, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await fixture.Client.SendAsync(request, Cancellation);
    }

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        (await ReadAsync(response)).GetProperty("code").GetString().Should().Be(code);
    }

    private static Task<JsonElement> ReadAsync(HttpResponseMessage response)
        => response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

    private sealed record Session(string AccessToken, string RefreshToken);
}
