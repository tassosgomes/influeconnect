using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.EndToEndTests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Creators - Profile")]
public sealed class ShowcaseProfileTest(RegistrationTestFixture fixture) : ShowcaseEditingTestBase(fixture)
{
    private const string ProfilePath = ShowcasePath + "/profile";
    private const string ValidName = "Ana Beatriz Souza";
    private const string ValidBio = "Escrevo sobre a comida da cidade.";
    private const string Emoji = "👩🏽‍💻";
    private const string IndicConjunct = "क्ष";

    [Fact(DisplayName = nameof(SaveReplacesBothValuesAndUpdatesTheDraft))]
    public async Task SaveReplacesBothValuesAndUpdatesTheDraft()
    {
        var token = await CreateSessionAsync();
        Fixture.Clock.Advance(TimeSpan.FromSeconds(1));
        using var response = await PutAsync(token, $" \t{ValidName}\u0085", $"\u00a0{ValidBio} \n");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await ReadAsync(response);
        saved.GetProperty("publicName").GetString().Should().Be(ValidName);
        saved.GetProperty("bio").GetString().Should().Be(ValidBio);
        saved.GetProperty("status").GetString().Should().Be("draft");
        saved.GetProperty("missing").EnumerateArray().Select(field => field.GetString())
            .Should().Equal("photo", "network", "baseCity", "mainNiche", "activePackage");
        saved.GetProperty("updatedAt").GetDateTimeOffset().Should().Be(Fixture.Clock.GetUtcNow());

        using var read = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        read.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonElement.DeepEquals(await ReadAsync(read), saved).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(TreatsAnIndicConjunctAsOneGrapheme))]
    public async Task TreatsAnIndicConjunctAsOneGrapheme()
    {
        var token = await CreateSessionAsync();
        using var response = await PutAsync(token, IndicConjunct, ValidBio);
        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
        problem.GetProperty("errors").TryGetProperty("publicName", out _).Should().BeTrue();
    }

    [Theory(DisplayName = nameof(EnforcesInclusiveGraphemeLimitsByField))]
    [InlineData("publicName", 1, false)]
    [InlineData("publicName", 2, true)]
    [InlineData("publicName", 60, true)]
    [InlineData("publicName", 61, false)]
    [InlineData("bio", 19, false)]
    [InlineData("bio", 20, true)]
    [InlineData("bio", 300, true)]
    [InlineData("bio", 301, false)]
    public async Task EnforcesInclusiveGraphemeLimitsByField(string field, int length, bool valid)
    {
        var token = await CreateSessionAsync();
        var visibleText = string.Concat(Enumerable.Repeat(Emoji, length));
        var input = $"\u0085 {visibleText}\t ";
        using var response = await PutAsync(token, field == "publicName" ? input : ValidName, field == "bio" ? input : ValidBio);
        if (valid)
        {
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await ReadAsync(response)).GetProperty(field).GetString().Should().Be(visibleText);
            return;
        }

        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
        problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).Should().Equal(field);
    }

    [Fact(DisplayName = nameof(RejectsContactPerFieldWithoutPersistingOrRecordingProfileText))]
    public async Task RejectsContactPerFieldWithoutPersistingOrRecordingProfileText()
    {
        const string deniedPhone = "21 90000-1234";
        const string deniedEmail = "nomereservado@privacidade.test";
        const string savedBio = "Exclusivo para medir a privacidade da vitrine.";
        var deniedBio = $"Outra frase exclusiva para captura. Ligue no {deniedPhone}.";
        var token = await CreateSessionAsync();
        var recorder = Fixture.ProfileTelemetry;
        recorder.Enabled = true;
        try
        {
            using var accepted = await PutAsync(token, ValidName, savedBio);
            accepted.StatusCode.Should().Be(HttpStatusCode.OK);

            using var rejected = await PutAsync(token, $"Ana {deniedEmail}", deniedBio);
            var problem = await AssertProblemAsync(rejected, HttpStatusCode.UnprocessableEntity, "CREATORS_CONTACT_INFO_NOT_ALLOWED");
            var errors = problem.GetProperty("errors");
            errors.GetProperty("publicName")[0].GetString().Should().Be($"Remova \"{deniedEmail}\".");
            errors.GetProperty("bio")[0].GetString().Should().Be($"Remova \"{deniedPhone}\".");
        }
        finally
        {
            recorder.Enabled = false;
        }

        using var read = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        var persisted = await ReadAsync(read);
        persisted.GetProperty("publicName").GetString().Should().Be(ValidName);
        persisted.GetProperty("bio").GetString().Should().Be(savedBio);

        recorder.Logs.Should().Contain(log => log.Contains("UPDATE creators.showcases", StringComparison.OrdinalIgnoreCase));
        recorder.Spans.Count(span => span.DisplayName.Contains("/showcases/me/profile", StringComparison.Ordinal)).Should().Be(2);
        var traceEntries = recorder.Spans.SelectMany(span => span.TagObjects
            .Concat(span.Events.SelectMany(item => item.Tags))
            .Select(tag => $"{tag.Key}={tag.Value}")
            .Concat([span.DisplayName, span.StatusDescription ?? "", .. span.Events.Select(item => item.Name)]));
        var recordedText = string.Join('\n', recorder.Logs.Concat(traceEntries));
        recordedText.Should().NotContainAny(savedBio, deniedBio, deniedPhone, deniedEmail);
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        (await db.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM creators.outbox_messages")
            .SingleAsync(Cancellation)).Should().Be(0);
    }

    [Fact(DisplayName = nameof(RequiresAnExistingShowcaseForTheAuthenticatedAccount))]
    public async Task RequiresAnExistingShowcaseForTheAuthenticatedAccount()
    {
        var owner = await CreateSessionAsync();
        var other = await CreateSessionAsync(start: false);
        using var response = await PutAsync(other, ValidName, ValidBio);
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");

        using var read = await SendAsync(HttpMethod.Get, ShowcasePath, owner);
        (await ReadAsync(read)).GetProperty("publicName").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact(DisplayName = nameof(RequiresACreatorSession))]
    public async Task RequiresACreatorSession()
    {
        using var anonymous = await PutAsync(null, ValidName, ValidBio);
        await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized, "CREATORS_UNAUTHENTICATED");
        var advertiser = await CreateSessionAsync(start: false, role: "advertiser");
        using var forbidden = await PutAsync(advertiser, ValidName, ValidBio);
        await AssertProblemAsync(forbidden, HttpStatusCode.Forbidden, "CREATORS_FORBIDDEN");
    }

    [Fact(DisplayName = nameof(ReturnsTheModuleValidationCodeForMalformedBodies))]
    public async Task ReturnsTheModuleValidationCodeForMalformedBodies()
    {
        var token = await CreateSessionAsync();
        using var response = await SendAsync(HttpMethod.Put, ProfilePath, token,
            new StringContent("""{"publicName":99,"bio":[]}""", Encoding.UTF8, "application/json"));
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
    }

    private Task<HttpResponseMessage> PutAsync(string? token, string publicName, string bio)
        => SendAsync(HttpMethod.Put, ProfilePath, token, JsonContent.Create(new { publicName, bio }));
}
