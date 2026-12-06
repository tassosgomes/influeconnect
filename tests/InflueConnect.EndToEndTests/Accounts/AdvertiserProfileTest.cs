using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Accounts - AdvertiserProfile")]
public sealed class AdvertiserProfileTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string ProfilePath = "/api/v1/accounts/me/advertiser-profile";
    private const string RegionsPath = "/api/v1/regions/states";
    private const string SegmentsPath = "/api/v1/advertiser-segments";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory(DisplayName = nameof(SavesAndReadsTheAdvertiserProfile))]
    [InlineData("national", null, null, "Nacional")]
    [InlineData("state", "SP", null, "São Paulo")]
    [InlineData("municipality", "RJ", "3304557", "Rio de Janeiro - RJ")]
    public async Task SavesAndReadsTheAdvertiserProfile(
        string scope, string? stateCode, string? municipalityCode, string label)
    {
        var token = await SignInAsync("advertiser");
        (await CurrentAccountAsync(token)).TryGetProperty("advertiserProfile", out _).Should().BeFalse();

        using var first = await SaveAsync(token, "pets",
            new { scope = "municipality", stateCode = "CE", municipalityCode = "2304400" });
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        using var response = await SaveAsync(token, "food-bakery", Region(scope, stateCode, municipalityCode));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await ReadAsync(response);
        var segment = saved.GetProperty("segment");
        segment.GetProperty("id").GetString().Should().Be("food-bakery");
        segment.GetProperty("name").GetString().Should().Be("Padarias e confeitarias");
        var region = saved.GetProperty("targetRegion");
        region.GetProperty("scope").GetString().Should().Be(scope);
        region.GetProperty("label").GetString().Should().Be(label);
        AssertOptionalCode(region, "stateCode", stateCode);
        AssertOptionalCode(region, "municipalityCode", municipalityCode);

        var current = await CurrentAccountAsync(token);
        JsonElement.DeepEquals(current.GetProperty("advertiserProfile"), saved).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(ListsExactlyTheApprovedSegments))]
    public async Task ListsExactlyTheApprovedSegments()
    {
        using var response = await fixture.Client.GetAsync(SegmentsPath, Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var segments = (await ReadAsync(response)).GetProperty("data").EnumerateArray().ToArray();
        segments.Select(segment => segment.GetProperty("id").GetString()).Should().BeEquivalentTo(
        [
            "food-restaurants", "food-bakery", "food-grocery", "fashion-apparel", "fashion-shoes-accessories",
            "kids", "beauty-noninvasive", "fitness", "wellness", "home-decor", "construction", "pets",
            "education", "tech-electronics", "automotive", "tourism", "events-entertainment",
            "professional-services", "gifts-stationery", "real-estate"
        ]);
    }

    [Fact(DisplayName = nameof(ListsAllStatesAndMunicipalitiesForTheRequestedState))]
    public async Task ListsAllStatesAndMunicipalitiesForTheRequestedState()
    {
        using var statesResponse = await fixture.Client.GetAsync(RegionsPath, Cancellation);
        statesResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var states = (await ReadAsync(statesResponse)).GetProperty("data");
        states.GetArrayLength().Should().Be(27);
        states.EnumerateArray().Select(state => state.GetProperty("code").GetString()).Should().OnlyHaveUniqueItems();
        states.EnumerateArray().Single(state => state.GetProperty("code").GetString() == "RJ")
            .GetProperty("name").GetString().Should().Be("Rio de Janeiro");

        using var municipalitiesResponse = await fixture.Client.GetAsync($"{RegionsPath}/RJ/municipalities", Cancellation);
        municipalitiesResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var municipalities = (await ReadAsync(municipalitiesResponse)).GetProperty("data");
        municipalities.GetArrayLength().Should().Be(92);
        municipalities.EnumerateArray().Should().OnlyContain(city => city.GetProperty("code").GetString()!.StartsWith("33"));
        municipalities.EnumerateArray().Single(city => city.GetProperty("code").GetString() == "3303302")
            .GetProperty("name").GetString().Should().Be("Niterói");
    }

    [Fact(DisplayName = nameof(RejectsMunicipalityListForUnknownState))]
    public async Task RejectsMunicipalityListForUnknownState()
    {
        using var response = await fixture.Client.GetAsync($"{RegionsPath}/ZZ/municipalities", Cancellation);
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "CREATORS_STATE_NOT_FOUND");
    }

    [Fact(DisplayName = nameof(RejectsUnrelatedMunicipalityAndIncoherentScope))]
    public async Task RejectsUnrelatedMunicipalityAndIncoherentScope()
    {
        var token = await SignInAsync("advertiser");
        using var unrelated = await SaveAsync(token, "pets",
            new { scope = "municipality", stateCode = "SP", municipalityCode = "3304557" });
        await AssertProblemAsync(unrelated, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_REGION_INVALID");

        using var incoherent = await SaveAsync(token, "pets", new { scope = "national", stateCode = "SP" });
        await AssertProblemAsync(incoherent, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_REGION_INVALID");
        (await CurrentAccountAsync(token)).TryGetProperty("advertiserProfile", out _).Should().BeFalse();
    }

    [Theory(DisplayName = nameof(RejectsUnavailableSegment))]
    [InlineData("nonexistent-segment", false)]
    [InlineData("inactive-test-segment", true)]
    public async Task RejectsUnavailableSegment(string segmentId, bool inactive)
    {
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        if (inactive)
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO accounts.advertiser_segments (id, name, is_active) VALUES ({segmentId}, 'Inactive test segment', false)",
                Cancellation);
        }

        try
        {
            var token = await SignInAsync("advertiser");
            using var response = await SaveAsync(token, segmentId, new { scope = "national" });
            await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_SEGMENT_NOT_AVAILABLE");
            using var list = await fixture.Client.GetAsync(SegmentsPath, Cancellation);
            list.StatusCode.Should().Be(HttpStatusCode.OK);
            (await ReadAsync(list)).GetProperty("data").EnumerateArray()
                .Should().NotContain(segment => segment.GetProperty("id").GetString() == segmentId);
        }
        finally
        {
            if (inactive)
            {
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM accounts.advertiser_segments WHERE id = {segmentId}", CancellationToken.None);
            }
        }
    }

    [Fact(DisplayName = nameof(OnlyAnAuthenticatedAdvertiserCanSaveAProfile))]
    public async Task OnlyAnAuthenticatedAdvertiserCanSaveAProfile()
    {
        using var anonymous = await SaveAsync(null, "pets", new { scope = "national" });
        await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized, "ACCOUNTS_UNAUTHENTICATED");

        var token = await SignInAsync("creator");
        using var creator = await SaveAsync(token, "pets", new { scope = "national" });
        await AssertProblemAsync(creator, HttpStatusCode.Forbidden, "ACCOUNTS_NOT_ADVERTISER");
        (await CurrentAccountAsync(token)).TryGetProperty("advertiserProfile", out _).Should().BeFalse();
    }

    private async Task<string> SignInAsync(string role)
    {
        var email = $"profile-{Guid.CreateVersion7():N}@example.com";
        const string password = "Advertiser-test-password";
        using var registration = await fixture.Client.PostAsJsonAsync("/api/v1/accounts",
            new { email, password, role, name = "Conta de teste", isAdult = true, acceptedTermsVersion = "2026-12-01" },
            Cancellation);
        registration.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var login = await fixture.Client.PostAsJsonAsync("/api/v1/auth/login", new { email, password }, Cancellation);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await ReadAsync(login)).GetProperty("session").GetProperty("accessToken").GetString()!;
    }

    private async Task<HttpResponseMessage> SaveAsync(string? token, string segmentId, object targetRegion)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, ProfilePath)
        {
            Content = JsonContent.Create(new { segmentId, targetRegion })
        };
        request.Headers.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
        return await fixture.Client.SendAsync(request, Cancellation);
    }

    private async Task<JsonElement> CurrentAccountAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/accounts/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await fixture.Client.SendAsync(request, Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private static Dictionary<string, string> Region(string scope, string? stateCode, string? municipalityCode)
    {
        var region = new Dictionary<string, string> { ["scope"] = scope };
        if (stateCode is not null) region["stateCode"] = stateCode;
        if (municipalityCode is not null) region["municipalityCode"] = municipalityCode;
        return region;
    }

    private static void AssertOptionalCode(JsonElement region, string property, string? code)
    {
        region.TryGetProperty(property, out var value).Should().Be(code is not null);
        if (code is not null) value.GetString().Should().Be(code);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var problem = await ReadAsync(response);
        problem.GetProperty("code").GetString().Should().Be(code);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    private static Task<JsonElement> ReadAsync(HttpResponseMessage response)
        => response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
}
