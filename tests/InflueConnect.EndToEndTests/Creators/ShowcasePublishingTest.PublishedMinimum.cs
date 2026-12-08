using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

public sealed partial class ShowcasePublishingTest
{
    private const string MinimumTrait = "Creators - Published Minimum";
    private const string NetworksPath = ShowcasePath + "/networks";
    private const string PackagesPath = ShowcasePath + "/packages";

    [Theory(DisplayName = nameof(RejectsRemovingTheLastActivePackage))]
    [InlineData("POST", "/pause")]
    [InlineData("DELETE", "")]
    [Trait("EndToEnd", MinimumTrait)]
    public async Task RejectsRemovingTheLastActivePackage(string method, string suffix)
    {
        var (token, published) = await PublishedShowcaseAsync();
        var active = published.GetProperty("packages")[0].GetProperty("id").GetGuid();
        var outbox = await OutboxAsync();
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await SendAsync(new HttpMethod(method), $"{PackagesPath}/{active}{suffix}", token);
        await AssertMissingMinimumAsync(response, "activePackage");
        await AssertUnchangedAsync(token, published, outbox);
    }

    [Fact(DisplayName = nameof(RejectsRemovingTheOnlyNetwork))]
    [Trait("EndToEnd", MinimumTrait)]
    public async Task RejectsRemovingTheOnlyNetwork()
    {
        var (token, published) = await PublishedShowcaseAsync();
        var outbox = await OutboxAsync();
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await SendAsync(HttpMethod.Put, NetworksPath, token,
            JsonContent.Create(new { networks = Array.Empty<object>(), confirmPause = true }));
        await AssertMissingMinimumAsync(response, "network");
        await AssertUnchangedAsync(token, published, outbox);
    }

    [Theory(DisplayName = nameof(RequiresConfirmationBeforeSavingFollowersOutOfRange))]
    [InlineData(null)]
    [InlineData(false)]
    [Trait("EndToEnd", MinimumTrait)]
    public async Task RequiresConfirmationBeforeSavingFollowersOutOfRange(bool? confirmPause)
    {
        var (token, published) = await PublishedShowcaseAsync(twoNetworks: true);
        var outbox = await OutboxAsync();
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await UpdateLargestNetworkAsync(token, confirmPause);
        var problem = await AssertProblemAsync(response, HttpStatusCode.Conflict, "CREATORS_PAUSE_CONFIRMATION_REQUIRED");
        problem.TryGetProperty("missing", out _).Should().BeFalse();
        await AssertUnchangedAsync(token, published, outbox);
    }

    [Fact(DisplayName = nameof(ConfirmedCorrectionPersistsThePauseAndNetworkEvents))]
    [Trait("EndToEnd", MinimumTrait)]
    public async Task ConfirmedCorrectionPersistsThePauseAndNetworkEvents()
    {
        var (token, published) = await PublishedShowcaseAsync(twoNetworks: true);
        var existing = (await OutboxAsync()).Select(message => message.Id).ToHashSet();
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await UpdateLargestNetworkAsync(token, confirmPause: true);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await CurrentAsync(token);
        JsonNode.DeepEquals(Snapshot(await ReadAsync(response)), Snapshot(saved)).Should().BeTrue();
        saved.GetProperty("status").GetString().Should().Be("paused");
        saved.GetProperty("followersInRange").GetBoolean().Should().BeFalse();
        saved.GetProperty("networks").EnumerateArray()
            .Single(item => item.GetProperty("network").GetString() == "tiktok")
            .GetProperty("declaredFollowers").GetInt32().Should().Be(120_000);
        JsonElement.DeepEquals(saved.GetProperty("packages"), published.GetProperty("packages")).Should().BeTrue();

        var events = (await OutboxAsync()).Where(message => !existing.Contains(message.Id)).ToArray();
        events.Select(message => message.Type).Should().BeEquivalentTo([ShowcaseNetworkChanged.Type, ShowcasePaused.Type]);
        var networkEvent = events.Single(message => message.Type == ShowcaseNetworkChanged.Type);
        using var details = JsonDocument.Parse(networkEvent.Payload);
        details.RootElement.GetProperty("network").GetString().Should().Be("tiktok");
        foreach (var message in events)
        {
            using var payload = JsonDocument.Parse(message.Payload);
            payload.RootElement.GetProperty("showcaseId").GetGuid().Should().Be(saved.GetProperty("id").GetGuid());
        }
    }

    [Fact(DisplayName = nameof(RejectsRepublicationAfterTheConfirmedCorrection))]
    [Trait("EndToEnd", MinimumTrait)]
    public async Task RejectsRepublicationAfterTheConfirmedCorrection()
    {
        var (token, _) = await PublishedShowcaseAsync(twoNetworks: true);
        using var corrected = await UpdateLargestNetworkAsync(token, confirmPause: true);
        corrected.StatusCode.Should().Be(HttpStatusCode.OK);
        var paused = await CurrentAsync(token);
        var outbox = await OutboxAsync();

        using var response = await SendAsync(HttpMethod.Post, PublishPath, token);
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_FOLLOWERS_OUT_OF_RANGE");
        await AssertUnchangedAsync(token, paused, outbox);
    }

    [Fact(DisplayName = nameof(ConcurrentPausesLeaveOneActivePackage))]
    [Trait("EndToEnd", MinimumTrait)]
    public async Task ConcurrentPausesLeaveOneActivePackage()
    {
        var (token, published) = await PublishedShowcaseAsync(twoPackages: true);
        var packages = published.GetProperty("packages");
        var responses = await RunShowcaseWritesUnderContentionAsync(
            () => PausePackageAsync(token, packages[0].GetProperty("id").GetGuid()),
            () => PausePackageAsync(token, packages[1].GetProperty("id").GetGuid()));
        using var first = responses[0];
        using var second = responses[1];
        responses.Select(response => response.StatusCode).Should()
            .BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity]);
        await AssertMissingMinimumAsync(responses.Single(response => !response.IsSuccessStatusCode), "activePackage");

        var current = await CurrentAsync(token);
        current.GetProperty("status").GetString().Should().Be("published");
        current.GetProperty("missing").GetArrayLength().Should().Be(0);
        current.GetProperty("packages").EnumerateArray().Select(package => package.GetProperty("status").GetString())
            .Should().BeEquivalentTo(["active", "paused"]);
        (await PublicationEventsAsync()).Select(message => message.Type).Should()
            .BeEquivalentTo([ShowcasePublished.Type, ShowcaseUpdated.Type]);
    }

    private async Task<(string Token, JsonElement Published)> PublishedShowcaseAsync(
        bool twoNetworks = false, bool twoPackages = false)
    {
        var token = await ConfirmedSessionAsync();
        await FillAsync(token);
        if (twoNetworks)
        {
            await SaveAsync("networks", token, new { networks = Networks(32_000) });
        }
        if (twoPackages)
        {
            await AddPackageAsync(token, "Segundo pacote ativo");
        }
        return (token, await ChangeAsync(PublishPath, token, "published"));
    }

    private static object[] Networks(int tiktokFollowers) =>
    [
        new { network = "instagram", handle = "vitrinedeteste", declaredFollowers = 12_400 },
        new { network = "tiktok", handle = "vitrinedeteste", declaredFollowers = tiktokFollowers },
    ];

    private Task<HttpResponseMessage> UpdateLargestNetworkAsync(string token, bool? confirmPause)
    {
        var networks = Networks(120_000);
        var body = confirmPause is { } confirm ? JsonContent.Create(new { networks, confirmPause = confirm })
            : JsonContent.Create(new { networks });
        return SendAsync(HttpMethod.Put, NetworksPath, token, body);
    }

    private Task<HttpResponseMessage> PausePackageAsync(string token, Guid id)
        => SendAsync(HttpMethod.Post, $"{PackagesPath}/{id}/pause", token);

    private async Task AssertUnchangedAsync(string token, JsonElement before, OutboxMessage[] outbox)
    {
        JsonNode.DeepEquals(Snapshot(await CurrentAsync(token)), Snapshot(before)).Should().BeTrue();
        (await OutboxAsync()).Select(message => message.Id).Should().BeEquivalentTo(outbox.Select(message => message.Id));
    }

    private static JsonNode Snapshot(JsonElement showcase)
    {
        var snapshot = JsonNode.Parse(showcase.GetRawText())!;
        var photo = snapshot["photo"]!;
        photo["url"] = new Uri(photo["url"]!.GetValue<string>()).AbsolutePath;
        return snapshot;
    }

    private async Task<OutboxMessage[]> OutboxAsync()
    {
        await using var scope = Fixture.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<CreatorsDbContext>().OutboxMessages.ToArrayAsync(Cancellation);
    }

    private static async Task AssertMissingMinimumAsync(HttpResponseMessage response, string missing)
    {
        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity,
            "CREATORS_PUBLISHED_MINIMUM_REQUIRED");
        problem.GetProperty("missing").EnumerateArray().Select(item => item.GetString()).Should().Equal(missing);
    }
}
