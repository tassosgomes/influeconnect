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
[Trait("EndToEnd", "Creators - Positioning")]
public sealed class ShowcasePositioningTest(RegistrationTestFixture fixture) : ShowcaseEditingTestBase(fixture)
{
    private const string NichesPath = "/api/v1/creator-niches";
    private const string PositioningPath = ShowcasePath + "/positioning";
    private const string Rio = "3304557";
    private const string SaoPaulo = "3550308";

    [Fact(DisplayName = nameof(ListsAllActiveNichesAnonymouslyInDisplayOrder))]
    public async Task ListsAllActiveNichesAnonymouslyInDisplayOrder()
    {
        var niches = await ListNichesAsync();
        niches.Select(item => (Id: item.GetProperty("id").GetString(), Name: item.GetProperty("name").GetString()))
            .Should().Equal(
            [
                ("food", "Gastronomia"), ("fashion", "Moda"), ("beauty", "Beleza e autocuidado"),
                ("fitness", "Fitness e esportes"), ("wellness", "Bem-estar"), ("parenting", "Maternidade e família"),
                ("home-decor", "Casa e decoração"), ("travel", "Viagem e turismo"), ("entertainment", "Entretenimento e cultura pop"),
                ("music-dance", "Música e dança"), ("humor", "Humor"), ("tech-games", "Tecnologia e games"),
                ("education-career", "Educação e carreira"), ("finance-business", "Finanças e negócios"), ("pets", "Pets"),
                ("automotive", "Automotivo"), ("arts-crafts", "Arte e artesanato"), ("local-life", "Vida na cidade e dicas locais")
            ]);
    }

    [Fact(DisplayName = nameof(SavesTheOnlyNicheAsMainAndReturnsLabelsOnReload))]
    public async Task SavesTheOnlyNicheAsMainAndReturnsLabelsOnReload()
    {
        var token = await CreateSessionAsync();
        var draft = await GetAsync(token);
        draft.GetProperty("baseCity").ValueKind.Should().Be(JsonValueKind.Null);
        draft.GetProperty("niches").GetArrayLength().Should().Be(0);
        draft.GetProperty("mainNicheId").ValueKind.Should().Be(JsonValueKind.Null);

        var saved = await SaveAsync(token, new(Rio, ["food"]));
        var city = saved.GetProperty("baseCity");
        city.GetProperty("name").GetString().Should().Be("Rio de Janeiro");
        city.GetProperty("stateCode").GetString().Should().Be("RJ");
        city.GetProperty("code").GetString().Should().Be(Rio);
        saved.GetProperty("mainNicheId").GetString().Should().Be("food");
        saved.GetProperty("niches").EnumerateArray().Single().GetProperty("name").GetString().Should().Be("Gastronomia");
        saved.GetProperty("missing").EnumerateArray().Select(item => item.GetString())
            .Should().Equal("publicName", "photo", "bio", "network", "activePackage");
        JsonElement.DeepEquals(saved, await GetAsync(token)).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(ReplacesPositioningAndKeepsItInOtherEdits))]
    public async Task ReplacesPositioningAndKeepsItInOtherEdits()
    {
        var token = await CreateSessionAsync();
        await SaveAsync(token, new(Rio, ["fashion", "travel"], "fashion"));
        var replacement = await SaveAsync(token, new(SaoPaulo, ["local-life", "food", "travel"], "travel"));
        replacement.GetProperty("baseCity").GetProperty("name").GetString().Should().Be("São Paulo");
        NicheIds(replacement).Should().Equal("food", "travel", "local-life");
        replacement.GetProperty("mainNicheId").GetString().Should().Be("travel");

        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var equivalent = await SaveAsync(token, new(SaoPaulo, ["travel", "food", "local-life"], "travel"));
        JsonElement.DeepEquals(replacement, equivalent).Should().BeTrue();

        using var profile = await SendAsync(HttpMethod.Put, ShowcasePath + "/profile", token,
            JsonContent.Create(new { publicName = "Perfil Teste", bio = "Faço conteúdo sobre viagens locais." }));
        profile.StatusCode.Should().Be(HttpStatusCode.OK);
        AssertSamePositioning(replacement, await ReadAsync(profile));

        using var networks = await SendAsync(HttpMethod.Put, ShowcasePath + "/networks", token,
            JsonContent.Create(new { networks = new[] { new { network = "instagram", handle = "perfil.teste", declaredFollowers = 2000 } } }));
        networks.StatusCode.Should().Be(HttpStatusCode.OK);
        AssertSamePositioning(replacement, await ReadAsync(networks));
        AssertSamePositioning(replacement, await GetAsync(token));
    }

    [Theory(DisplayName = nameof(RejectsAnInvalidReplacementWithoutChangingTheDraft))]
    [InlineData("0000000", new[] { "fashion" }, null, 422, "CREATORS_MUNICIPALITY_NOT_FOUND")]
    [InlineData("3304557", new[] { "food", "travel" }, null, 422, "CREATORS_MAIN_NICHE_REQUIRED")]
    [InlineData("3304557", new[] { "food", "travel", "pets", "fashion" }, "food", 400, "CREATORS_VALIDATION_ERROR")]
    [InlineData("3304557", new[] { "food", "travel" }, "pets", 400, "CREATORS_VALIDATION_ERROR")]
    [InlineData("3304557", new[] { "food", "food" }, "food", 400, "CREATORS_VALIDATION_ERROR")]
    [InlineData("3304557", new[] { "unlisted" }, null, 422, "CREATORS_NICHE_NOT_AVAILABLE")]
    [InlineData("3304557", new string[] { }, null, 400, "CREATORS_VALIDATION_ERROR")]
    [InlineData("330455", new[] { "fashion" }, null, 400, "CREATORS_VALIDATION_ERROR")]
    public async Task RejectsAnInvalidReplacementWithoutChangingTheDraft(
        string municipality, string[] ids, string? mainNiche, int status, string code)
    {
        var token = await CreateSessionAsync();
        var baseline = await SaveAsync(token, new(SaoPaulo, ["beauty"]));
        using var response = await PutAsync(token, new(municipality, ids, mainNiche));
        await AssertProblemAsync(response, (HttpStatusCode)status, code);
        JsonElement.DeepEquals(baseline, await GetAsync(token)).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(RetainsAnInactiveNicheOnlyForExistingAssignments))]
    public async Task RetainsAnInactiveNicheOnlyForExistingAssignments()
    {
        var existing = await CreateSessionAsync();
        var other = await CreateSessionAsync();
        await SaveAsync(existing, new(Rio, ["food"]));

        await SetFoodActiveAsync(false);
        try
        {
            (await ListNichesAsync()).Select(item => item.GetProperty("id").GetString())
                .Should().HaveCount(17).And.NotContain("food");
            NicheIds(await GetAsync(existing)).Should().Equal("food");

            var retained = await SaveAsync(existing, new(SaoPaulo, ["food", "travel"], "food"));
            NicheIds(retained).Should().Equal("food", "travel");
            retained.GetProperty("mainNicheId").GetString().Should().Be("food");

            await AssertFoodUnavailableAsync(other);
            await SaveAsync(existing, new(SaoPaulo, ["travel"]));
            await AssertFoodUnavailableAsync(existing);
        }
        finally
        {
            await SetFoodActiveAsync(true);
        }
    }

    [Fact(DisplayName = nameof(RequiresACreatorWithAnExistingDraft))]
    public async Task RequiresACreatorWithAnExistingDraft()
    {
        var request = new PositioningSubmission(Rio, ["food"]);
        using var anonymous = await PutAsync(null, request);
        await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized, "CREATORS_UNAUTHENTICATED");
        using var forbidden = await PutAsync(await CreateSessionAsync(start: false, role: "advertiser"), request);
        await AssertProblemAsync(forbidden, HttpStatusCode.Forbidden, "CREATORS_FORBIDDEN");
        using var missing = await PutAsync(await CreateSessionAsync(start: false), request);
        await AssertProblemAsync(missing, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");
    }

    private async Task AssertFoodUnavailableAsync(string token)
    {
        using var response = await PutAsync(token, new(Rio, ["food"]));
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_NICHE_NOT_AVAILABLE");
    }

    private async Task SetFoodActiveAsync(bool active)
    {
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE creators.niches SET is_active = {active} WHERE id = 'food'", Cancellation);
    }

    private async Task<JsonElement.ArrayEnumerator> ListNichesAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, NichesPath, null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await ReadAsync(response)).GetProperty("data").EnumerateArray();
    }

    private Task<HttpResponseMessage> PutAsync(string? token, PositioningSubmission submission)
        => SendAsync(HttpMethod.Put, PositioningPath, token, JsonContent.Create(submission));

    private async Task<JsonElement> SaveAsync(string token, PositioningSubmission submission)
    {
        using var response = await PutAsync(token, submission);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private async Task<JsonElement> GetAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private static IEnumerable<string?> NicheIds(JsonElement showcase)
        => showcase.GetProperty("niches").EnumerateArray().Select(item => item.GetProperty("id").GetString());

    private static void AssertSamePositioning(JsonElement expected, JsonElement actual)
    {
        foreach (var field in new[] { "baseCity", "niches", "mainNicheId" })
        {
            JsonElement.DeepEquals(expected.GetProperty(field), actual.GetProperty(field)).Should().BeTrue();
        }
    }

    private sealed record PositioningSubmission(string MunicipalityCode, string[] NicheIds, string? MainNicheId = null);
}
