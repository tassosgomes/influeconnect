using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.EndToEndTests.Accounts;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Creators - MediaKit")]
public sealed class ShowcaseMediaKitTest(RegistrationTestFixture fixture) : ShowcaseEditingTestBase(fixture)
{
    private const string MediaKitPath = ShowcasePath + "/media-kit";
    private const string InstagramPost = "https://instagram.com/p/Trabalho";
    private const string RioCode = "3304557";
    private const string NiteroiCode = "3303302";

    [Theory(DisplayName = nameof(AcceptsPublicationAndPersistsTheCanonicalUrl))]
    [InlineData("instagram.com/p/ABC_1", "https://instagram.com/p/ABC_1", "instagram")]
    [InlineData("https://www.instagram.com/reel/ABC-2/?igsh=privado#origem", "https://www.instagram.com/reel/ABC-2/", "instagram")]
    [InlineData("https://instagram.com/reels/ABC_3", "https://instagram.com/reels/ABC_3", "instagram")]
    [InlineData("https://instagram.com/tv/ABC_4/", "https://instagram.com/tv/ABC_4/", "instagram")]
    [InlineData("https://instagram.com/perfil/p/ABC_5", "https://instagram.com/perfil/p/ABC_5", "instagram")]
    [InlineData("https://instagram.com/perfil.teste/reel/ABC_6", "https://instagram.com/perfil.teste/reel/ABC_6", "instagram")]
    [InlineData("https://instagram.com/perfil/reels/ABC_7", "https://instagram.com/perfil/reels/ABC_7", "instagram")]
    [InlineData("https://instagram.com/perfil/tv/ABC_8", "https://instagram.com/perfil/tv/ABC_8", "instagram")]
    [InlineData("https://www.tiktok.com/@perfil/video/123456?share=privado", "https://www.tiktok.com/@perfil/video/123456", "tiktok")]
    [InlineData("tiktok.com/@perfil.teste/photo/123456/", "https://tiktok.com/@perfil.teste/photo/123456/", "tiktok")]
    [InlineData("https://tiktok.com/t/ZT_123", "https://tiktok.com/t/ZT_123", "tiktok")]
    [InlineData("https://vm.tiktok.com/ZM_123/?share=privado", "https://vm.tiktok.com/ZM_123/", "tiktok")]
    [InlineData("vt.tiktok.com/ZS_123/", "https://vt.tiktok.com/ZS_123/", "tiktok")]
    public async Task AcceptsPublicationAndPersistsTheCanonicalUrl(string url, string canonical, string network)
    {
        var token = await CreateSessionAsync();
        var saved = await SaveAsync(token, [new("Trabalho de teste", url)]);
        var work = Works(saved).Single();
        work.GetProperty("title").GetString().Should().Be("Trabalho de teste");
        work.GetProperty("url").GetString().Should().Be(canonical);
        work.GetProperty("network").GetString().Should().Be(network);
        JsonElement.DeepEquals(saved, await GetAsync(token)).Should().BeTrue();
    }

    [Theory(DisplayName = nameof(RejectsUnsupportedLinksWithExamplesAndKeepsSavedWork))]
    [InlineData("instagram.com/perfil")]
    [InlineData("https://tiktok.com/@perfil")]
    [InlineData("https://example.test/reel/ABC")]
    [InlineData("https://instagram.com.exemplo.com/reel/ABC")]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://instagram.com/reel/ABC")]
    [InlineData("http://instagram.com:8080/reel/ABC")]
    [InlineData("https://instagram.com:443/reel/ABC")]
    [InlineData("https://usuario:senha@instagram.com/reel/ABC")]
    [InlineData("https://@instagram.com/reel/ABC")]
    [InlineData("https://instagram.com/reel/")]
    [InlineData("https://tiktok.com/t/")]
    [InlineData("https://vm.tiktok.com")]
    [InlineData("https://vt.tiktok.com/um/dois")]
    [InlineData("https://instagram.com/perfil/../reel/ABC")]
    public async Task RejectsUnsupportedLinksWithExamplesAndKeepsSavedWork(string url)
    {
        var token = await CreateSessionAsync();
        var saved = await SaveAsync(token, [new("Já publicado", InstagramPost)]);
        using var response = await PutAsync(token, [new("Trabalho de teste", url)]);
        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_WORK_URL_NOT_SUPPORTED");
        problem.GetProperty("errors").GetProperty("works[0].url")[0].GetString()
            .Should().Contain("instagram.com/reel/").And.Contain("tiktok.com/@voce/video/");
        JsonElement.DeepEquals(saved, await GetAsync(token)).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(PersistsReplacementOrderAndAudienceAndClearsTheOptionalSection))]
    public async Task PersistsReplacementOrderAndAudienceAndClearsTheOptionalSection()
    {
        var token = await CreateSessionAsync();
        var initial = await GetAsync(token);
        var first = new Work("Primeira publicação", InstagramPost);
        var second = new Work("Segunda publicação", "vt.tiktok.com/ZS_123/");
        var third = new Work("Terceira publicação", "instagram.com/reel/C123");
        var audience = new Audience(["18-24", "25-34"], "women", [RioCode, NiteroiCode]);

        await SaveAsync(token, [first, second, third], audience);
        var replacement = await SaveAsync(token, [third, first with { Title = "Novo título" }, second], audience);
        Titles(await GetAsync(token)).Should().Equal(third.Title, "Novo título", second.Title);
        var projection = MediaKit(replacement).GetProperty("audience");
        projection.GetProperty("ageRanges").EnumerateArray().Select(value => value.GetString())
            .Should().Equal("18-24", "25-34");
        projection.GetProperty("predominantGender").GetString().Should().Be("women");
        projection.GetProperty("municipalities").EnumerateArray().Select(city =>
                (city.GetProperty("code").GetString(), city.GetProperty("name").GetString(), city.GetProperty("stateCode").GetString()))
            .Should().Equal((RioCode, "Rio de Janeiro", "RJ"), (NiteroiCode, "Niterói", "RJ"));

        using var positioning = await SendAsync(HttpMethod.Put, ShowcasePath + "/positioning", token,
            JsonContent.Create(new { municipalityCode = RioCode, nicheIds = new[] { "food" } }));
        positioning.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonElement.DeepEquals(MediaKit(replacement), MediaKit(await ReadAsync(positioning))).Should().BeTrue();

        var cleared = await SaveAsync(token, []);
        JsonElement.DeepEquals(MediaKit(initial), MediaKit(cleared)).Should().BeTrue();
        JsonElement.DeepEquals(cleared, await GetAsync(token)).Should().BeTrue();
        cleared.GetProperty("missing").EnumerateArray().Select(item => item.GetString())
            .Should().NotContain("mediaKit").And.NotContain("audience").And.NotContain("works");
    }

    [Fact(DisplayName = nameof(AcceptsExactlySixWorksAndRejectsASeventhAtomically))]
    public async Task AcceptsExactlySixWorksAndRejectsASeventhAtomically()
    {
        var token = await CreateSessionAsync();
        var works = Enumerable.Range(1, 7).Select(index => new Work($"Publicação {index}", InstagramPost)).ToArray();
        var saved = await SaveAsync(token, works[..6]);
        Titles(saved).Should().Equal(works[..6].Select(work => work.Title));
        using var response = await PutAsync(token, works);
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
        JsonElement.DeepEquals(saved, await GetAsync(token)).Should().BeTrue();
    }

    [Theory(DisplayName = nameof(RejectsContactInTitleUsingTheSharedRule))]
    [InlineData("Escreva para pessoa@example.test")]
    [InlineData("Fale comigo em (21) 90000-0000")]
    [InlineData("Conheça meu site www.example.com")]
    public async Task RejectsContactInTitleUsingTheSharedRule(string title)
    {
        var token = await CreateSessionAsync();
        using var response = await PutAsync(token, [new(title, InstagramPost)]);
        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_CONTACT_INFO_NOT_ALLOWED");
        problem.GetProperty("errors").TryGetProperty("works[0].title", out _).Should().BeTrue();
        Works(await GetAsync(token)).Should().BeEmpty();
    }

    [Theory(DisplayName = nameof(RejectsInvalidAudienceWithoutSavingWorks))]
    [InlineData(new[] { "18-24", "25-34", "55+" }, null, new string[] { }, 400)]
    [InlineData(new[] { "18-24", "18-24" }, null, new string[] { }, 400)]
    [InlineData(new[] { "60-69" }, null, new string[] { }, 400)]
    [InlineData(new string[] { }, "unknown", new string[] { }, 400)]
    [InlineData(new string[] { }, null, new[] { RioCode, NiteroiCode, "3550308", "3106200" }, 400)]
    [InlineData(new string[] { }, null, new[] { RioCode, RioCode }, 400)]
    [InlineData(new string[] { }, null, new[] { "330455" }, 400)]
    [InlineData(new string[] { }, null, new[] { "0000000" }, 422)]
    public async Task RejectsInvalidAudienceWithoutSavingWorks(string[] ages, string? gender, string[] cities, int status)
    {
        var token = await CreateSessionAsync();
        using var response = await PutAsync(token, [new("Trabalho válido", InstagramPost)], new(ages, gender, cities));
        await AssertProblemAsync(response, (HttpStatusCode)status,
            status == 400 ? "CREATORS_VALIDATION_ERROR" : "CREATORS_MUNICIPALITY_NOT_FOUND");
        Works(await GetAsync(token)).Should().BeEmpty();
    }

    [Fact(DisplayName = nameof(RequiresAnAuthenticatedCreatorAndExistingShowcase))]
    public async Task RequiresAnAuthenticatedCreatorAndExistingShowcase()
    {
        using var anonymous = await PutAsync(null, []);
        await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized, "CREATORS_UNAUTHENTICATED");
        using var forbidden = await PutAsync(await CreateSessionAsync(start: false, role: "advertiser"), []);
        await AssertProblemAsync(forbidden, HttpStatusCode.Forbidden, "CREATORS_FORBIDDEN");
        using var missing = await PutAsync(await CreateSessionAsync(start: false), []);
        await AssertProblemAsync(missing, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");
    }

    private static JsonElement MediaKit(JsonElement showcase) => showcase.GetProperty("mediaKit");
    private static JsonElement.ArrayEnumerator Works(JsonElement showcase) => MediaKit(showcase).GetProperty("works").EnumerateArray();
    private static IEnumerable<string?> Titles(JsonElement showcase) => Works(showcase).Select(work => work.GetProperty("title").GetString());

    private Task<HttpResponseMessage> PutAsync(string? token, Work[] works, Audience? audience = null)
        => SendAsync(HttpMethod.Put, MediaKitPath, token, JsonContent.Create(new { works, audience }));

    private async Task<JsonElement> SaveAsync(string token, Work[] works, Audience? audience = null)
    {
        using var response = await PutAsync(token, works, audience);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private async Task<JsonElement> GetAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private sealed record Work(string Title, string Url);
    private sealed record Audience(string[] AgeRanges, string? PredominantGender, string[] MunicipalityCodes);
}
