using System.Diagnostics;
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
[Trait("EndToEnd", "Creators - Packages")]
public sealed class ShowcasePackagesTest(RegistrationTestFixture fixture) : ShowcaseEditingTestBase(fixture)
{
    private const string PackagesPath = ShowcasePath + "/packages";
    private const string NetworksPath = ShowcasePath + "/networks";
    private const string Instagram = "instagram";
    private const string TikTok = "tiktok";

    private static readonly PackageSubmission DefaultPackage =
        new("1 Reels no seu espaço", Instagram, "Gravo no local, edito e publico no feed.", 35_000);

    [Fact(DisplayName = nameof(CreatesActivePackageAndReturnsItInTheShowcase))]
    public async Task CreatesActivePackageAndReturnsItInTheShowcase()
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var created = await CreatePackageAsync(token, DefaultPackage);

        created.Should().Be(new PackageView(created.Id, DefaultPackage.Title, Instagram,
            DefaultPackage.Description, 35_000, "active"));
        (await GetShowcaseAsync(token)).Packages.Should().Equal(created);
        (await GetShowcaseAsync(token)).Missing.Should().NotContain("activePackage");
    }

    [Fact(DisplayName = nameof(PersistsPackageCreationOrder))]
    public async Task PersistsPackageCreationOrder()
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var first = await CreatePackageAsync(token, DefaultPackage with { Title = "Vídeo primeiro" });
        var second = await CreatePackageAsync(token, DefaultPackage with { Title = "Stories depois" });
        (await GetShowcaseAsync(token)).Packages.Should().Equal(first, second);
    }

    [Theory(DisplayName = nameof(RejectsInvalidPackageFields))]
    [InlineData(null, "priceInCents")]
    [InlineData(0, "priceInCents")]
    [InlineData(-1, "priceInCents")]
    [InlineData(100_000_001, "priceInCents")]
    [InlineData(150, "title")]
    [InlineData(150, "description")]
    [InlineData(150, "network")]
    public async Task RejectsInvalidPackageFields(int? price, string field)
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var submission = field switch
        {
            "title" => DefaultPackage with { Title = "x" },
            "description" => DefaultPackage with { Description = "Curta" },
            "network" => DefaultPackage with { Network = "youtube" },
            _ => DefaultPackage with { PriceInCents = price }
        };

        using var response = await SubmitPackageAsync(HttpMethod.Post, PackagesPath, token, submission);
        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
        problem.GetProperty("errors").GetProperty(field).GetArrayLength().Should().BePositive();
        (await GetShowcaseAsync(token)).Packages.Should().BeEmpty();
    }

    [Theory(DisplayName = nameof(CreateRejectsContactInformation))]
    [InlineData("title", "Fale com criacao@example.test")]
    [InlineData("description", "Chame no WhatsApp (21) 90000-0000 para ter detalhes.")]
    public async Task CreateRejectsContactInformation(string field, string text)
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var submission = field == "title" ? DefaultPackage with { Title = text } : DefaultPackage with { Description = text };
        using var response = await SubmitPackageAsync(HttpMethod.Post, PackagesPath, token, submission);
        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_CONTACT_INFO_NOT_ALLOWED");
        problem.GetProperty("errors").GetProperty(field).GetArrayLength().Should().BePositive();
        (await GetShowcaseAsync(token)).Packages.Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(CreateRequiresDraftAndLinkedNetwork))]
    public async Task CreateRequiresDraftAndLinkedNetwork()
    {
        var noDraft = await CreateSessionAsync(start: false);
        using var missing = await SubmitPackageAsync(HttpMethod.Post, PackagesPath, noDraft, DefaultPackage);
        await AssertProblemAsync(missing, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");

        var token = await SessionWithNetworksAsync(TikTok);
        using var unlinked = await SubmitPackageAsync(HttpMethod.Post, PackagesPath, token, DefaultPackage);
        await AssertProblemAsync(unlinked, HttpStatusCode.UnprocessableEntity, "CREATORS_PACKAGE_NETWORK_NOT_LINKED");
        (await GetShowcaseAsync(token)).Packages.Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(EditsAllFieldsAndPreservesPausedStatus))]
    public async Task EditsAllFieldsAndPreservesPausedStatus()
    {
        var token = await SessionWithNetworksAsync(Instagram, TikTok);
        var item = await CreatePackageAsync(token, DefaultPackage);
        await ChangeStatusAsync(token, item.Id, "pause");
        var updates = new PackageSubmission("Vídeo curto", TikTok, "Vídeo com um roteiro combinado.", 28_050);
        using var response = await SubmitPackageAsync(HttpMethod.Put, PackagePath(item.Id), token, updates);

        var edited = await ReadPackageAsync(response, HttpStatusCode.OK);
        edited.Should().Be(new PackageView(item.Id, updates.Title, TikTok, updates.Description, 28_050, "paused"));
        (await GetShowcaseAsync(token)).Packages.Should().Equal(edited);
        (await GetShowcaseAsync(token)).Missing.Should().Contain("activePackage");
        using var removeOld = await SaveNetworksAsync(token, TikTok);
        removeOld.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(InvalidEditsLeaveThePackageUnchanged))]
    public async Task InvalidEditsLeaveThePackageUnchanged()
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var item = await CreatePackageAsync(token, DefaultPackage);
        var path = PackagePath(item.Id);

        using var invalidPrice = await SubmitPackageAsync(HttpMethod.Put, path, token, DefaultPackage with { PriceInCents = 0 });
        await AssertProblemAsync(invalidPrice, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
        using var unlinked = await SubmitPackageAsync(HttpMethod.Put, path, token, DefaultPackage with { Network = TikTok });
        await AssertProblemAsync(unlinked, HttpStatusCode.UnprocessableEntity, "CREATORS_PACKAGE_NETWORK_NOT_LINKED");
        using var contact = await SubmitPackageAsync(HttpMethod.Put, path, token,
            DefaultPackage with { Description = "Consulte mais detalhes em meusite.com.br." });
        await AssertProblemAsync(contact, HttpStatusCode.UnprocessableEntity, "CREATORS_CONTACT_INFO_NOT_ALLOWED");
        (await GetShowcaseAsync(token)).Packages.Should().Equal(item);
    }

    [Fact(DisplayName = nameof(PauseAndReactivateAreIdempotent))]
    public async Task PauseAndReactivateAreIdempotent()
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var item = await CreatePackageAsync(token, DefaultPackage);

        await AssertIdempotentStatusAsync(token, item, "pause", "paused");
        (await GetShowcaseAsync(token)).Missing.Should().Contain("activePackage");
        await AssertIdempotentStatusAsync(token, item, "reactivate", "active");
        (await GetShowcaseAsync(token)).Missing.Should().NotContain("activePackage");
    }

    [Fact(DisplayName = nameof(DeletesThePackagePermanently))]
    public async Task DeletesThePackagePermanently()
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var item = await CreatePackageAsync(token, DefaultPackage);
        using var response = await SendAsync(HttpMethod.Delete, PackagePath(item.Id), token);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetShowcaseAsync(token)).Packages.Should().BeEmpty();
        (await GetShowcaseAsync(token)).Missing.Should().Contain("activePackage");

        using var repeat = await SendAsync(HttpMethod.Delete, PackagePath(item.Id), token);
        await AssertPackageNotFoundAsync(repeat);
        using var removeNetwork = await SaveNetworksAsync(token);
        removeNetwork.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory(DisplayName = nameof(TargetingForeignOrAbsentPackagesReturnsTheSameProblem))]
    [InlineData("PUT", "")]
    [InlineData("POST", "/pause")]
    [InlineData("POST", "/reactivate")]
    [InlineData("DELETE", "")]
    public async Task TargetingForeignOrAbsentPackagesReturnsTheSameProblem(string method, string suffix)
    {
        var owner = await SessionWithNetworksAsync(Instagram);
        var other = await SessionWithNetworksAsync(Instagram);
        var item = await CreatePackageAsync(owner, DefaultPackage);
        foreach (var id in new[] { item.Id, Guid.CreateVersion7() })
        {
            using var response = await SendAsync(new HttpMethod(method), PackagePath(id) + suffix, other,
                method == "PUT" ? JsonContent.Create(DefaultPackage) : null);
            await AssertPackageNotFoundAsync(response);
        }

        (await GetShowcaseAsync(owner)).Packages.Should().Equal(item);
    }

    [Theory(DisplayName = nameof(CannotRemoveNetworkUsedByAnActiveOrPausedPackage))]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CannotRemoveNetworkUsedByAnActiveOrPausedPackage(bool paused)
    {
        var token = await SessionWithNetworksAsync(Instagram, TikTok);
        var item = await CreatePackageAsync(token, DefaultPackage with { Network = TikTok });
        if (paused)
        {
            await ChangeStatusAsync(token, item.Id, "pause");
        }

        using var before = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        using var response = await SaveNetworksAsync(token, Instagram);
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_NETWORK_IN_USE");
        using var after = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        JsonElement.DeepEquals(await ReadAsync(before), await ReadAsync(after)).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(ConcurrentCreatesCannotExceedTenIncludingPausedPackages))]
    public async Task ConcurrentCreatesCannotExceedTenIncludingPausedPackages()
    {
        var token = await SessionWithNetworksAsync(Instagram);
        var paused = await CreatePackageAsync(token, DefaultPackage);
        await ChangeStatusAsync(token, paused.Id, "pause");
        for (var index = 0; index < 8; index++)
        {
            await CreatePackageAsync(token, DefaultPackage);
        }

        await using var lockScope = Fixture.CreateScope();
        var locker = lockScope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        await using var transaction = await locker.Database.BeginTransactionAsync(Cancellation);
        await locker.Database.ExecuteSqlRawAsync("SELECT id FROM creators.showcases FOR UPDATE", Cancellation);

        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var first = SubmitPackageAsync(HttpMethod.Post, PackagesPath, token, DefaultPackage with { Title = "Primeira disputa" });
        var second = SubmitPackageAsync(HttpMethod.Post, PackagesPath, token, DefaultPackage with { Title = "Segunda disputa" });
        try
        {
            await WaitForConcurrentWritersAsync();
        }
        finally
        {
            await transaction.CommitAsync(Cancellation);
        }

        var responses = await Task.WhenAll(first, second);
        using var firstResponse = responses[0];
        using var secondResponse = responses[1];
        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.Created, HttpStatusCode.UnprocessableEntity]);
        await AssertProblemAsync(responses.Single(response => !response.IsSuccessStatusCode),
            HttpStatusCode.UnprocessableEntity, "CREATORS_PACKAGE_LIMIT_REACHED");

        var packages = (await GetShowcaseAsync(token)).Packages;
        packages.Should().HaveCount(10);
        packages.Single(package => package.Id == paused.Id).Status.Should().Be("paused");
        packages.Should().ContainSingle(package => package.Title.EndsWith("disputa", StringComparison.Ordinal));
    }

    private async Task WaitForConcurrentWritersAsync()
    {
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        var timer = Stopwatch.StartNew();
        do
        {
            var waiting = await db.Database.SqlQueryRaw<int>(
                """SELECT count(*)::integer AS "Value" FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND query LIKE '%showcase%'""")
                .SingleAsync(Cancellation);
            if (waiting >= 2)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(25), Cancellation);
        } while (timer.Elapsed < TimeSpan.FromSeconds(5));

        Assert.Fail("Both package requests must wait on the held showcase lock.");
    }

    private async Task AssertIdempotentStatusAsync(string token, PackageView item, string action, string status)
    {
        var changed = await ChangeStatusAsync(token, item.Id, action);
        changed.Should().Be(item with { Status = status });
        var first = await GetShowcaseAsync(token);
        first.Packages.Should().Equal(changed);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        (await ChangeStatusAsync(token, item.Id, action)).Should().Be(changed);
        (await GetShowcaseAsync(token)).UpdatedAt.Should().Be(first.UpdatedAt);
    }

    private async Task<string> SessionWithNetworksAsync(params string[] networks)
    {
        var token = await CreateSessionAsync();
        using var response = await SaveNetworksAsync(token, networks);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return token;
    }

    private Task<HttpResponseMessage> SaveNetworksAsync(string token, params string[] networks)
        => SendAsync(HttpMethod.Put, NetworksPath, token, JsonContent.Create(new
        {
            networks = networks.Select(network => new { network, handle = "creator.profile", declaredFollowers = 12_000 })
        }));

    private async Task<PackageView> CreatePackageAsync(string token, PackageSubmission submission)
    {
        using var response = await SubmitPackageAsync(HttpMethod.Post, PackagesPath, token, submission);
        var package = await ReadPackageAsync(response, HttpStatusCode.Created);
        package.Id.Should().NotBeEmpty();
        response.Headers.Location?.OriginalString.Should().Be(PackagePath(package.Id));
        return package;
    }

    private async Task<PackageView> ChangeStatusAsync(string token, Guid id, string operation)
    {
        using var response = await SendAsync(HttpMethod.Post, PackagePath(id) + "/" + operation, token);
        return await ReadPackageAsync(response, HttpStatusCode.OK);
    }

    private async Task<ShowcaseView> GetShowcaseAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ShowcaseView>(Cancellation))!;
    }

    private static string PackagePath(Guid id) => $"{PackagesPath}/{id:D}";

    private Task<HttpResponseMessage> SubmitPackageAsync(
        HttpMethod method, string path, string token, PackageSubmission submission)
        => SendAsync(method, path, token, JsonContent.Create(submission));

    private static async Task<PackageView> ReadPackageAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.Should().Be(status);
        return (await response.Content.ReadFromJsonAsync<PackageView>(Cancellation))!;
    }

    private static Task<JsonElement> AssertPackageNotFoundAsync(HttpResponseMessage response)
        => AssertProblemAsync(response, HttpStatusCode.NotFound, "CREATORS_PACKAGE_NOT_FOUND");

    private sealed record PackageSubmission(string Title, string Network, string Description, int? PriceInCents);
    private sealed record PackageView(Guid Id, string Title, string Network, string Description, int PriceInCents, string Status);
    private sealed record ShowcaseView(PackageView[] Packages, string[] Missing, DateTimeOffset UpdatedAt);
}
