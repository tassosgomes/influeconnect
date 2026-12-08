using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.EndToEndTests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Creators - Networks")]
public sealed class ShowcaseNetworksTest(RegistrationTestFixture fixture) : ShowcaseEditingTestBase(fixture)
{
    private const string NetworksPath = ShowcasePath + "/networks";

    [Theory(DisplayName = nameof(ClassifiesTheLargestNetworkAtEachBoundary))]
    [InlineData(999, null)]
    [InlineData(1_000, "nano")]
    [InlineData(9_999, "nano")]
    [InlineData(10_000, "micro")]
    [InlineData(100_000, "micro")]
    [InlineData(100_001, null)]
    public async Task ClassifiesTheLargestNetworkAtEachBoundary(int followers, string? expectedSize)
    {
        var token = await CreateSessionAsync();
        var draft = await SaveAsync(token, new("instagram", "@test.profile", followers), new("tiktok", "other", 700));
        draft.GetProperty("size").GetString().Should().Be(expectedSize);
        draft.GetProperty("followersInRange").GetBoolean().Should().Be(expectedSize is not null);
        Missing(draft).Should().NotContain("network");
        draft.GetProperty("status").GetString().Should().Be("draft");

        JsonElement.DeepEquals(await GetAsync(token), draft).Should().BeTrue();
    }

    [Theory(DisplayName = nameof(CanonicalizesAHandleAndDoesNotWriteForEquivalentInputs))]
    [InlineData("instagram", "@Ana.BIA", "Ana.BIA", "https://www.instagram.com/Ana.BIA/?utm_source=test")]
    [InlineData("tiktok", "@Ana.BIA", "Ana.BIA", "www.tiktok.com/@Ana.BIA/?lang=pt")]
    public async Task CanonicalizesAHandleAndDoesNotWriteForEquivalentInputs(
        string network, string atHandle, string rawHandle, string profileUrl)
    {
        var token = await CreateSessionAsync();
        var first = await SaveAsync(token, new NetworkSubmission(network, atHandle, 8_000));
        Network(first, network).GetProperty("handle").GetString().Should().Be("ana.bia");
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        JsonElement.DeepEquals(first, await SaveAsync(token, new NetworkSubmission(network, rawHandle, 8_000))).Should().BeTrue();
        JsonElement.DeepEquals(first, await SaveAsync(token, new NetworkSubmission(network, profileUrl, 8_000))).Should().BeTrue();
        (await ReadEventsAsync()).Should().ContainSingle();
    }

    [Theory(DisplayName = nameof(RejectsInvalidHandlesWithoutChangingTheDraft))]
    [InlineData("tiktok", "a")]
    [InlineData("tiktok", "abcdefghijklmnopqrstuvwxy")]
    [InlineData("instagram", "abcdefghijklmnopqrstuvwxyzabcde")]
    [InlineData("instagram", "https://www.tiktok.com/@other")]
    [InlineData("instagram", "instagram.com.example.test/other")]
    [InlineData("instagram", "@ação")]
    [InlineData("instagram", "instagram.com/alice/reels")]
    public async Task RejectsInvalidHandlesWithoutChangingTheDraft(string network, string handle)
    {
        var token = await CreateSessionAsync();
        var baseline = await GetAsync(token);
        using var response = await PutAsync(token, new NetworkSubmission(network, handle, 2_000));
        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_HANDLE_INVALID");
        problem.GetProperty("errors").GetProperty("networks[0].handle").GetArrayLength().Should().BePositive();
        JsonElement.DeepEquals(baseline, await GetAsync(token)).Should().BeTrue();
        (await ReadEventsAsync()).Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(RejectsDuplicateNetworksAtomically))]
    public async Task RejectsDuplicateNetworksAtomically()
    {
        var token = await CreateSessionAsync();
        var baseline = await SaveAsync(token, new NetworkSubmission("instagram", "original", 8_000));
        using var response = await PutAsync(token, new("instagram", "first", 2_000), new("instagram", "second", 5_000));
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_NETWORK_DUPLICATED");
        JsonElement.DeepEquals(baseline, await GetAsync(token)).Should().BeTrue();
        (await ReadEventsAsync()).Should().ContainSingle();
    }

    [Fact(DisplayName = nameof(ReplacesTheListAndAcceptsAnEmptyDraft))]
    public async Task ReplacesTheListAndAcceptsAnEmptyDraft()
    {
        var token = await CreateSessionAsync();
        var first = await SaveAsync(token, new("instagram", "first", 8_000), new("tiktok", "second", 30_000));
        first.GetProperty("size").GetString().Should().Be("micro");
        first.GetProperty("networks").GetArrayLength().Should().Be(2);
        Fixture.Clock.Advance(TimeSpan.FromSeconds(1));

        var second = await SaveAsync(token, new NetworkSubmission("instagram", "first", 8_000));
        second.GetProperty("size").GetString().Should().Be("nano");
        second.GetProperty("networks").GetArrayLength().Should().Be(1);
        JsonElement.DeepEquals(Network(first, "instagram"), Network(second, "instagram")).Should().BeTrue();

        var empty = await SaveAsync(token);
        empty.GetProperty("networks").GetArrayLength().Should().Be(0);
        empty.GetProperty("size").ValueKind.Should().Be(JsonValueKind.Null);
        empty.GetProperty("followersInRange").GetBoolean().Should().BeFalse();
        Missing(empty).Should().Contain("network");
        JsonElement.DeepEquals(await GetAsync(token), empty).Should().BeTrue();

        (await ReadEventsAsync()).Select(item => item.GetProperty("network").GetString())
            .Should().BeEquivalentTo(["instagram", "instagram", "tiktok", "tiktok"]);
    }

    [Fact(DisplayName = nameof(UsesTheLargestCountAndDoesNotSumTwoNanoNetworks))]
    public async Task UsesTheLargestCountAndDoesNotSumTwoNanoNetworks()
    {
        var token = await CreateSessionAsync();
        var draft = await SaveAsync(token, new("instagram", "first", 8_000), new("tiktok", "second", 9_000));
        draft.GetProperty("size").GetString().Should().Be("nano");
    }

    [Fact(DisplayName = nameof(TwoCreatorsCanDeclareTheSameHandle))]
    public async Task TwoCreatorsCanDeclareTheSameHandle()
    {
        var firstToken = await CreateSessionAsync();
        var secondToken = await CreateSessionAsync();
        var first = await SaveAsync(firstToken, new NetworkSubmission("instagram", "shared", 8_000));
        var second = await SaveAsync(secondToken, new NetworkSubmission("instagram", "@Shared", 30_000));
        Network(first, "instagram").GetProperty("handle").GetString().Should().Be("shared");
        Network(second, "instagram").GetProperty("handle").GetString().Should().Be("shared");
        JsonElement.DeepEquals(await GetAsync(firstToken), first).Should().BeTrue();
        JsonElement.DeepEquals(await GetAsync(secondToken), second).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(RecordsOnlyIdentifiersForTheChangedNetwork))]
    public async Task RecordsOnlyIdentifiersForTheChangedNetwork()
    {
        var token = await CreateSessionAsync();
        using var account = await SendAsync(HttpMethod.Get, "/api/v1/accounts/me", token);
        account.StatusCode.Should().Be(HttpStatusCode.OK);
        var accountId = (await ReadAsync(account)).GetProperty("id").GetGuid();

        var instagram = new NetworkSubmission("instagram", "private.first", 8_741);
        var tiktok = new NetworkSubmission("tiktok", "private.second", 12_453);
        var draft = await SaveAsync(token, instagram, tiktok);
        Fixture.Clock.Advance(TimeSpan.FromSeconds(1));
        var handleChanged = await SaveAsync(token, instagram with { Handle = "another.name" }, tiktok);
        Fixture.Clock.Advance(TimeSpan.FromSeconds(1));
        var followersChanged = await SaveAsync(token, instagram with { Handle = "another.name", DeclaredFollowers = 9_876 }, tiktok);
        var instagramAfter = Network(followersChanged, "instagram");
        instagramAfter.GetProperty("declaredFollowers").GetInt32().Should().Be(9_876);
        instagramAfter.GetProperty("updatedAt").GetDateTimeOffset().Should().Be(Fixture.Clock.GetUtcNow());
        Network(handleChanged, "instagram").GetProperty("handle").GetString().Should().Be("another.name");
        JsonElement.DeepEquals(Network(draft, "tiktok"), Network(followersChanged, "tiktok")).Should().BeTrue();

        var events = await ReadEventsAsync();
        events.Select(item => item.GetProperty("network").GetString())
            .Should().BeEquivalentTo(["instagram", "instagram", "instagram", "tiktok"]);
        foreach (var item in events)
        {
            item.EnumerateObject().Select(property => property.Name)
                .Should().BeEquivalentTo(["eventId", "occurredOn", "showcaseId", "accountId", "network"]);
            item.GetProperty("showcaseId").GetGuid().Should().Be(draft.GetProperty("id").GetGuid());
            item.GetProperty("accountId").GetGuid().Should().Be(accountId);
        }
    }

    [Fact(DisplayName = nameof(ConcurrentEquivalentWritesRecordOneNetworkChange))]
    public async Task ConcurrentEquivalentWritesRecordOneNetworkChange()
    {
        var token = await CreateSessionAsync();
        var writes = await Task.WhenAll(
            SaveAsync(token, new NetworkSubmission("instagram", "@Name", 12_000)),
            SaveAsync(token, new NetworkSubmission("instagram", "instagram.com/name", 12_000)));

        JsonElement.DeepEquals(writes[0], writes[1]).Should().BeTrue();
        JsonElement.DeepEquals(writes[0], await GetAsync(token)).Should().BeTrue();
        (await ReadEventsAsync()).Should().ContainSingle();
    }

    [Theory(DisplayName = nameof(RejectsMalformedNetworkInputs))]
    [InlineData("""{"networks":null}""")]
    [InlineData("""{"networks":[null]}""")]
    [InlineData("""{"networks":[{"network":"youtube","handle":"other","declaredFollowers":0}]}""")]
    [InlineData("""{"networks":[{"network":"instagram","handle":"other","declaredFollowers":-1}]}""")]
    [InlineData("""{"networks":[{"network":"instagram","handle":"other","declaredFollowers":1000000001}]}""")]
    [InlineData("""{"networks":[{"network":"instagram","handle":"other","declaredFollowers":8.5}]}""")]
    public async Task RejectsMalformedNetworkInputs(string request)
    {
        var token = await CreateSessionAsync();
        using var response = await SendAsync(HttpMethod.Put, NetworksPath, token,
            new StringContent(request, System.Text.Encoding.UTF8, "application/json"));
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
        (await ReadEventsAsync()).Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(RequiresACreatorWithAnExistingDraft))]
    public async Task RequiresACreatorWithAnExistingDraft()
    {
        using var anonymous = await PutAsync(null);
        await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized, "CREATORS_UNAUTHENTICATED");
        var advertiser = await CreateSessionAsync(start: false, role: "advertiser");
        using var forbidden = await PutAsync(advertiser);
        await AssertProblemAsync(forbidden, HttpStatusCode.Forbidden, "CREATORS_FORBIDDEN");
        var creatorWithoutDraft = await CreateSessionAsync(start: false);
        using var missing = await PutAsync(creatorWithoutDraft);
        await AssertProblemAsync(missing, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");
    }

    private Task<HttpResponseMessage> PutAsync(string? token, params NetworkSubmission[] networks)
        => SendAsync(HttpMethod.Put, NetworksPath, token, JsonContent.Create(new { networks }));

    private async Task<JsonElement> SaveAsync(string token, params NetworkSubmission[] networks)
    {
        using var response = await PutAsync(token, networks);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private async Task<JsonElement> GetAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private async Task<JsonElement[]> ReadEventsAsync()
    {
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        var messages = await db.OutboxMessages.AsNoTracking().ToListAsync(Cancellation);
        messages.Should().NotContain(message => message.Type != "vitrine.rede_alterada.v1");
        return messages.Select(message => JsonSerializer.Deserialize<JsonElement>(message.Payload)).ToArray();
    }

    private static JsonElement Network(JsonElement draft, string network)
        => draft.GetProperty("networks").EnumerateArray().Single(item => item.GetProperty("network").GetString() == network);

    private static IEnumerable<string?> Missing(JsonElement draft)
        => draft.GetProperty("missing").EnumerateArray().Select(item => item.GetString());

    private sealed record NetworkSubmission(string Network, string Handle, int DeclaredFollowers);
}
