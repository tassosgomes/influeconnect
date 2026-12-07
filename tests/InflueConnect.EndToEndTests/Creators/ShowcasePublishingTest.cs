using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Creators.Api.Extensions;
using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.EndToEndTests.Accounts;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Creators - Publishing")]
public sealed partial class ShowcasePublishingTest(RegistrationTestFixture fixture, PhotoStorageFixture minio)
    : ShowcaseEditingTestBase(fixture), IClassFixture<PhotoStorageFixture>
{
    private const string PublishPath = ShowcasePath + "/publish";
    private const string PausePath = ShowcasePath + "/pause";
    private const string Email = "showcase-publishing@example.test";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    protected override HttpClient ShowcaseClient => _client;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Fixture.Clock.UseCurrentTime();
        _factory = Fixture.WithPhotoStorage(minio.Endpoint, static _ => { });
        _factory.Services.GetRequiredService<IntegrationEventRegistry>().RegisterCreatorsEvents();
        _client = _factory.CreateClient();
    }

    public override async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }

    [Fact(DisplayName = nameof(EmailConfirmationPrecedesMinimumAndRange))]
    public async Task EmailConfirmationPrecedesMinimumAndRange()
    {
        var token = await CreateSessionAsync(email: Email);
        await SaveNetworksAsync(token, 999);

        using var denied = await SendAsync(HttpMethod.Post, PublishPath, token);
        var problem = await AssertProblemAsync(denied, HttpStatusCode.Forbidden, "ACCOUNTS_EMAIL_NOT_CONFIRMED");
        problem.TryGetProperty("missing", out _).Should().BeFalse();

        await ConfirmEmailAsync();
        using var incomplete = await SendAsync(HttpMethod.Post, PublishPath, token);
        await AssertProblemAsync(incomplete, HttpStatusCode.UnprocessableEntity, "CREATORS_SHOWCASE_INCOMPLETE");
        (await CurrentAsync(token)).GetProperty("networks")[0].GetProperty("declaredFollowers").GetInt32().Should().Be(999);
        (await PublicationEventsAsync()).Should().BeEmpty();
    }

    [Theory(DisplayName = nameof(ReportsMissingItemsInContractOrder))]
    [InlineData("all", new[] { "publicName", "photo", "bio", "network", "baseCity", "mainNiche", "activePackage" })]
    [InlineData("profile", new[] { "publicName", "bio" })]
    [InlineData("photo", new[] { "photo" })]
    [InlineData("networks", new[] { "network", "activePackage" })]
    [InlineData("positioning", new[] { "baseCity", "mainNiche" })]
    [InlineData("packages", new[] { "activePackage" })]
    public async Task ReportsMissingItemsInContractOrder(string skipped, string[] expected)
    {
        var token = await ConfirmedSessionAsync();
        if (skipped != "all")
        {
            await FillAsync(token, skipped: skipped);
        }

        using var response = await SendAsync(HttpMethod.Post, PublishPath, token);
        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_SHOWCASE_INCOMPLETE");
        problem.GetProperty("missing").EnumerateArray().Select(item => item.GetString()).Should().Equal(expected);
        (await CurrentAsync(token)).GetProperty("status").GetString().Should().Be("draft");
        (await PublicationEventsAsync()).Should().BeEmpty();
    }

    [Theory(DisplayName = nameof(RejectsFollowersOutsideBothBounds))]
    [InlineData(999)]
    [InlineData(100_001)]
    public async Task RejectsFollowersOutsideBothBounds(int followers)
    {
        var token = await ConfirmedSessionAsync();
        await FillAsync(token, followers);

        using var response = await SendAsync(HttpMethod.Post, PublishPath, token);
        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_FOLLOWERS_OUT_OF_RANGE");
        problem.TryGetProperty("missing", out _).Should().BeFalse();
        (await PublicationEventsAsync()).Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(RejectsPausingADraft))]
    public async Task RejectsPausingADraft()
    {
        var token = await CreateSessionAsync();
        using var response = await SendAsync(HttpMethod.Post, PausePath, token);
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_SHOWCASE_NOT_PUBLISHED");
        (await PublicationEventsAsync()).Should().BeEmpty();
    }

    [Theory(DisplayName = nameof(RequiresAnExistingShowcase))]
    [InlineData(PublishPath)]
    [InlineData(PausePath)]
    public async Task RequiresAnExistingShowcase(string path)
    {
        var token = await ConfirmedSessionAsync(start: false);
        using var response = await SendAsync(HttpMethod.Post, path, token);
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");
    }

    [Fact(DisplayName = nameof(CompletesTheJourneyWithAStoredPhoto))]
    public async Task CompletesTheJourneyWithAStoredPhoto()
    {
        var token = await ConfirmedSessionAsync();
        await FillAsync(token, followers: 1_000);
        var published = await ChangeAsync(PublishPath, token, "published");

        published.GetProperty("missing").GetArrayLength().Should().Be(0);
        published.GetProperty("publicName").GetString().Should().Be("Vitrine de teste");
        published.GetProperty("packages").GetArrayLength().Should().Be(1);
        var url = published.GetProperty("photo").GetProperty("url").GetString();
        using var photo = await minio.Http.GetAsync(url, Cancellation);
        photo.StatusCode.Should().Be(HttpStatusCode.OK);
        photo.Content.Headers.ContentType?.MediaType.Should().Be("image/webp");
        (await CurrentAsync(token)).GetProperty("publishedAt").GetDateTimeOffset()
            .Should().Be(published.GetProperty("publishedAt").GetDateTimeOffset());
    }

    [Fact(DisplayName = nameof(ConcurrentRetriesEmitOneEventAndRepublishingKeepsFirstPublication))]
    public async Task ConcurrentRetriesEmitOneEventAndRepublishingKeepsFirstPublication()
    {
        var token = await ConfirmedSessionAsync();
        await FillAsync(token, followers: 100_000);

        var first = await ChangeConcurrentlyAsync(PublishPath, token, "published");
        var original = first.GetProperty("publishedAt").GetDateTimeOffset();
        Fixture.Clock.Advance(TimeSpan.FromSeconds(2));
        var repeated = await ChangeAsync(PublishPath, token, "published");
        repeated.GetProperty("updatedAt").GetDateTimeOffset().Should().Be(original);
        var paused = await ChangeConcurrentlyAsync(PausePath, token, "paused");
        paused.GetProperty("publishedAt").GetDateTimeOffset().Should().Be(original);
        paused.GetProperty("missing").GetArrayLength().Should().Be(0);

        Fixture.Clock.Advance(TimeSpan.FromSeconds(2));
        var next = await ChangeAsync(PublishPath, token, "published");
        next.GetProperty("publishedAt").GetDateTimeOffset().Should().BeAfter(original);
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        var persisted = await db.Set<Showcase>().SingleAsync(Cancellation);
        persisted.FirstPublishedAt.Should().Be(original);
        persisted.PublishedAt.Should().Be(next.GetProperty("publishedAt").GetDateTimeOffset());

        var events = await PublicationEventsAsync();
        events.Select(e => e.Type).Should().BeEquivalentTo(
            new[] { ShowcasePublished.Type, ShowcasePublished.Type, ShowcasePaused.Type });
        foreach (var message in events)
        {
            AssertEventPayload(message, persisted.Id, persisted.AccountId);
        }
    }

    [Fact(DisplayName = nameof(PublishedEditsEmitOneEventWhilePausedEditsRemainEditable))]
    public async Task PublishedEditsEmitOneEventWhilePausedEditsRemainEditable()
    {
        var token = await ConfirmedSessionAsync();
        await FillAsync(token);
        await ChangeAsync(PublishPath, token, "published");
        Fixture.Clock.Advance(TimeSpan.FromSeconds(1));

        Func<Task>[] edits =
        [
            () => SaveProfileAsync(token, "Vitrine atualizada"),
            () => SaveNetworksAsync(token, 15_000),
            () => SavePositioningAsync(token, "3303302"),
            () => AddPackageAsync(token, "Um segundo vídeo"),
            () => SavePhotoAsync(token),
            () => SaveAsync("media-kit", token,
                new
                {
                    works = new[] { new { title = "Vídeo da cidade", url = "https://www.instagram.com/p/Exemplo/" } },
                    audience = (object?)null
                }),
        ];
        var updateCount = 0;
        foreach (var edit in edits)
        {
            await edit();
            (await PublicationEventsAsync()).Count(e => e.Type == ShowcaseUpdated.Type).Should().Be(++updateCount);
        }

        await SaveProfileAsync(token, "Vitrine atualizada");
        var edited = await CurrentAsync(token);
        edited.GetProperty("publicName").GetString().Should().Be("Vitrine atualizada");
        edited.GetProperty("status").GetString().Should().Be("published");

        await ChangeAsync(PausePath, token, "paused");
        await SaveProfileAsync(token, "Vitrine em pausa");
        (await CurrentAsync(token)).GetProperty("publicName").GetString().Should().Be("Vitrine em pausa");
        var events = await PublicationEventsAsync();
        events.Select(e => e.Type).Should().BeEquivalentTo(
            new[] { ShowcasePublished.Type, ShowcasePaused.Type }.Concat(Enumerable.Repeat(ShowcaseUpdated.Type, updateCount)));
        await using var scope = Fixture.CreateScope();
        var accountId = (await scope.ServiceProvider.GetRequiredService<IAccountRepository>()
            .FindIdByEmailAsync(Email, Cancellation))!.Value;
        foreach (var updated in events.Where(e => e.Type == ShowcaseUpdated.Type))
        {
            AssertEventPayload(updated, edited.GetProperty("id").GetGuid(), accountId);
        }
    }

    [Theory(DisplayName = nameof(ReactivationRestoresTheSameShowcaseState))]
    [InlineData("draft")]
    [InlineData("published")]
    [InlineData("paused")]
    public async Task ReactivationRestoresTheSameShowcaseState(string status)
    {
        var token = await ConfirmedSessionAsync();
        if (status != "draft")
        {
            await FillAsync(token);
            await ChangeAsync(PublishPath, token, "published");
        }
        if (status == "paused")
        {
            await ChangeAsync(PausePath, token, "paused");
        }
        var before = await CurrentAsync(token);
        var eventCount = (await PublicationEventsAsync()).Count;
        await using var scope = Fixture.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
        const string adminEmail = "publishing-admin@example.test";
        var provisioning = await scope.ServiceProvider.GetRequiredService<IProvisionAdmin>()
            .ExecuteAsync(new(adminEmail, "Publishing Admin"), Cancellation);
        provisioning.IsSuccess.Should().BeTrue();
        var adminId = (await accounts.FindIdByEmailAsync(adminEmail, Cancellation))!.Value;
        var admin = scope.ServiceProvider.GetRequiredService<IAccessTokenIssuer>()
            .Issue(adminId, "admin", Fixture.Clock.GetUtcNow().AddMinutes(15), sessionVersion: null);
        var creatorId = (await accounts.FindIdByEmailAsync(Email, Cancellation))!.Value;

        await SetAccountStatusAsync(creatorId, admin, "suspend");
        using var denied = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        await AssertProblemAsync(denied, HttpStatusCode.Forbidden, "ACCOUNTS_ACCOUNT_SUSPENDED");
        await SetAccountStatusAsync(creatorId, admin, "reactivate");

        var after = await CurrentAsync(await SignInShowcaseAsync(Email));
        after.GetProperty("status").GetString().Should().Be(status);
        foreach (var field in new[] { "id", "publicName", "publishedAt", "updatedAt" })
        {
            after.GetProperty(field).GetRawText().Should().Be(before.GetProperty(field).GetRawText());
        }
        (await PublicationEventsAsync()).Should().HaveCount(eventCount);
    }

    private async Task<string> ConfirmedSessionAsync(bool start = true)
    {
        var session = await CreateSessionAsync(start: start, email: Email);
        await ConfirmEmailAsync();
        return session;
    }

    private async Task ConfirmEmailAsync()
    {
        await Fixture.DispatchAsync(Cancellation);
        var email = Fixture.Mailbox.Messages.Single(message => message.Recipient == Email);
        var url = new Uri(email.Text.Split('\n')[^1]);
        var token = QueryHelpers.ParseQuery(url.Query)["token"].ToString();
        using var confirmation = await Fixture.Client.PostAsJsonAsync("/api/v1/accounts/email-confirmations",
            new { token }, Cancellation);
        confirmation.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private async Task FillAsync(string token, int followers = 12_400, string? skipped = null)
    {
        if (skipped != "profile")
        {
            await SaveProfileAsync(token, "Vitrine de teste");
        }
        if (skipped != "photo")
        {
            await SavePhotoAsync(token);
        }
        if (skipped != "networks")
        {
            await SaveNetworksAsync(token, followers);
            if (skipped != "packages")
            {
                await AddPackageAsync(token, "Vídeo local");
            }
        }
        if (skipped != "positioning")
        {
            await SavePositioningAsync(token, "3304557");
        }
    }

    private Task SaveProfileAsync(string token, string publicName)
        => SaveAsync("profile", token, new { publicName, bio = "Mostro o comércio e os passeios da cidade." });

    private Task SaveNetworksAsync(string token, int followers)
        => SaveAsync("networks", token, new { networks = new[] { new { network = "instagram", handle = "vitrinedeteste", declaredFollowers = followers } } });

    private Task SavePositioningAsync(string token, string municipalityCode)
        => SaveAsync("positioning", token, new { municipalityCode, nicheIds = new[] { "food" }, mainNicheId = "food" });

    private async Task AddPackageAsync(string token, string title)
    {
        using var response = await SendAsync(HttpMethod.Post, ShowcasePath + "/packages", token,
            JsonContent.Create(new { title, network = "instagram", description = "Vídeo editado.", priceInCents = 25000 }));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private async Task SavePhotoAsync(string token)
    {
        const string mediaType = "image/jpeg";
        var image = PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg);
        using var authorization = await SendAsync(HttpMethod.Post, ShowcasePath + "/photo-uploads", token,
            JsonContent.Create(new { contentType = mediaType, sizeInBytes = image.Length }));
        authorization.StatusCode.Should().Be(HttpStatusCode.Created);
        var upload = await ReadAsync(authorization);
        using var bytes = new ByteArrayContent(image);
        bytes.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        using var sent = await minio.Http.PutAsync(upload.GetProperty("uploadUrl").GetString(), bytes, Cancellation);
        sent.StatusCode.Should().Be(HttpStatusCode.OK);
        await SaveAsync("photo", token, new { uploadId = upload.GetProperty("uploadId").GetGuid(), crop = new { x = 0, y = 0, size = 400 } });
    }

    private async Task SaveAsync(string step, string token, object data)
    {
        using var response = await SendAsync(HttpMethod.Put, $"{ShowcasePath}/{step}", token, JsonContent.Create(data));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<JsonElement> ChangeConcurrentlyAsync(string path, string token, string status)
    {
        var results = await Task.WhenAll(ChangeAsync(path, token, status), ChangeAsync(path, token, status));
        results[0].GetProperty("updatedAt").GetDateTimeOffset().Should().Be(results[1].GetProperty("updatedAt").GetDateTimeOffset());
        return results[0];
    }

    private async Task<JsonElement> ChangeAsync(string path, string token, string status)
    {
        using var response = await SendAsync(HttpMethod.Post, path, token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var showcase = await ReadAsync(response);
        showcase.GetProperty("status").GetString().Should().Be(status);
        return showcase;
    }

    private async Task<JsonElement> CurrentAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private async Task<List<OutboxMessage>> PublicationEventsAsync()
    {
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        return await db.OutboxMessages.Where(message => message.Type == ShowcasePublished.Type ||
            message.Type == ShowcasePaused.Type || message.Type == ShowcaseUpdated.Type).ToListAsync(Cancellation);
    }

    private static void AssertEventPayload(OutboxMessage message, Guid showcaseId, Guid accountId)
    {
        using var payload = JsonDocument.Parse(message.Payload);
        payload.RootElement.EnumerateObject().Select(property => property.Name).Should()
            .BeEquivalentTo(new[] { "eventId", "occurredOn", "showcaseId", "accountId" });
        payload.RootElement.GetProperty("showcaseId").GetGuid().Should().Be(showcaseId);
        payload.RootElement.GetProperty("accountId").GetGuid().Should().Be(accountId);
    }

    private async Task SetAccountStatusAsync(Guid id, string admin, string action)
    {
        using var response = await SendAsync(HttpMethod.Post, $"/api/v1/admin/accounts/{id}/{action}", admin,
            JsonContent.Create(new { reason = "Verificação da recuperação da vitrine." }));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
