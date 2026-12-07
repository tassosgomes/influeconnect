using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.EndToEndTests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

public abstract class ShowcaseEditingTestBase(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string ShowcasePassword = "Showcase-edit-test-password";
    protected const string ShowcasePath = "/api/v1/showcases/me";
    protected static CancellationToken Cancellation => TestContext.Current.CancellationToken;
    protected RegistrationTestFixture Fixture { get; } = fixture;
    protected virtual HttpClient ShowcaseClient => Fixture.Client;

    public virtual async ValueTask InitializeAsync()
    {
        await Fixture.ResetAsync(Cancellation);
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE creators.showcases, creators.outbox_messages, creators.photo_deletions CASCADE", Cancellation);
    }

    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected async Task<string> CreateSessionAsync(bool start = true, string role = "creator", string? email = null)
    {
        email ??= $"showcase-{Guid.CreateVersion7():N}@example.test";
        using var registration = await Fixture.Client.PostAsJsonAsync("/api/v1/accounts",
            new { email, password = ShowcasePassword, role, name = "Conta de teste", isAdult = true, acceptedTermsVersion = "2026-12-01" },
            Cancellation);
        registration.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var token = await SignInShowcaseAsync(email);
        if (start)
        {
            using var draft = await SendAsync(HttpMethod.Post, ShowcasePath, token);
            draft.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        return token;
    }

    protected async Task<string> SignInShowcaseAsync(string email)
    {
        using var login = await Fixture.Client.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password = ShowcasePassword }, Cancellation);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await login.Content.ReadFromJsonAsync<LoginOutput>(Cancellation))!.Session!.AccessToken;
    }

    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await ShowcaseClient.SendAsync(request, Cancellation);
    }

    protected static Task<JsonElement> ReadAsync(HttpResponseMessage response)
        => response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

    protected static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var problem = await ReadAsync(response);
        problem.GetProperty("status").GetInt32().Should().Be((int)status);
        problem.GetProperty("code").GetString().Should().Be(code);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        return problem;
    }
}
