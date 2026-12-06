using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Infra.Data.Identity;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Infra.Persistence.Outbox;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", RegistrationTestCollection.Name)]
public sealed class RegisterAccountTest(RegistrationTestFixture fixture) : IAsyncLifetime
{
    private const string RegisterPath = "/api/v1/accounts";
    private const string ConfirmPath = "/api/v1/accounts/email-confirmations";
    private const string TermsVersion = "2026-12-01";
    private const string Email = "creator@example.test";
    private const string Password = "Eight-characters";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync(Cancellation);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = nameof(ReturnsCurrentTerms))]
    public async Task ReturnsCurrentTerms()
    {
        using var response = await fixture.Client.GetAsync("/api/v1/terms/current", Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var terms = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        terms.GetProperty("version").GetString().Should().Be(TermsVersion);
        terms.GetProperty("url").GetString().Should().Be("http://localhost:3000/termos/2026-12-01");
        terms.GetProperty("publishedAt").GetDateTimeOffset().Should().Be(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    }

    [Fact(DisplayName = nameof(RegistersAccountAndDeliversConfirmation))]
    public async Task RegistersAccountAndDeliversConfirmation()
    {
        using var response = await RegisterAsync();
        await AssertAcceptedAsync(response);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var account = await db.Set<Account>().Include(account => account.TermsAcceptances).SingleAsync(Cancellation);
        account.Email.Should().Be(Email);
        account.Role.Should().Be("creator");
        account.EmailConfirmed.Should().BeFalse();
        account.TermsAcceptances.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { Version = TermsVersion, AcceptedAt = fixture.Clock.GetUtcNow() });
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AccountCredential>>();
        var credential = await userManager.FindByIdAsync(account.Id.ToString());
        credential.Should().NotBeNull();
        credential!.Id.Should().Be(account.Id);
        credential.Email.Should().Be(Email);
        credential.PasswordHash.Should().NotBeNull().And.NotBe(Password);
        (await userManager.FindByEmailAsync(Email))?.Id.Should().Be(account.Id);
        (await userManager.CheckPasswordAsync(credential, Password)).Should().BeTrue();

        var created = await db.OutboxMessages.SingleAsync(Cancellation);
        created.Type.Should().Be(AccountCreated.Type);
        using var eventJson = JsonDocument.Parse(created.Payload);
        eventJson.RootElement.EnumerateObject().Select(property => property.Name)
            .Should().BeEquivalentTo(new[] { "accountId", "role", "method", "eventId", "occurredOn" });
        eventJson.RootElement.GetProperty("method").GetString().Should().Be("password");
        await fixture.DispatchAsync(Cancellation);
        var message = fixture.Mailbox.Messages.Should().ContainSingle().Subject;
        message.EventId.Should().Be(created.Id);
        message.Recipient.Should().Be(Email);
        message.Text.Should().Contain("http://localhost:3000/confirmar-email?token=");
        var token = await db.Set<OneTimeToken>().SingleAsync(Cancellation);
        token.Hash.Should().NotBe(ReadToken());
        token.ExpiresAt.Should().Be(fixture.Clock.GetUtcNow().AddHours(48));
    }

    [Fact(DisplayName = nameof(DuplicateEmailHasSameResponseAndSendsNotice))]
    public async Task DuplicateEmailHasSameResponseAndSendsNotice()
    {
        using var first = await RegisterAsync();
        using var second = await RegisterAsync(email: Email.ToUpperInvariant(), role: "advertiser");
        await AssertAcceptedAsync(first);
        await AssertAcceptedAsync(second);
        first.Headers.Select(header => header.Key).Should().BeEquivalentTo(second.Headers.Select(header => header.Key));
        await fixture.DispatchAsync(Cancellation);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<Account>().SingleAsync(Cancellation)).Role.Should().Be("creator");
        (await db.Set<AccountCredential>().CountAsync(Cancellation)).Should().Be(1);
        var notice = await db.OutboxMessages.SingleAsync(message => message.Type == ExistingEmailRegistration.Type, Cancellation);
        notice.ProcessedOn.Should().NotBeNull();
        notice.Payload.Should().NotContain(Email);
        var message = fixture.Mailbox.Messages.Single(mail => mail.EventId == notice.Id);
        message.Text.Should().Contain("/entrar").And.Contain("/esqueci-senha").And.NotContain("token=");
    }

    [Fact(DisplayName = nameof(ConcurrentRegistrationCreatesOneAccount))]
    public async Task ConcurrentRegistrationCreatesOneAccount()
    {
        var responses = await Task.WhenAll(RegisterAsync(), RegisterAsync(Email.ToUpperInvariant()));
        foreach (var response in responses)
        {
            using (response)
            {
                await AssertAcceptedAsync(response);
            }
        }

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<Account>().CountAsync(Cancellation)).Should().Be(1);
        (await db.OutboxMessages.Select(message => message.Type).ToListAsync(Cancellation))
            .Should().BeEquivalentTo(new[] { AccountCreated.Type, ExistingEmailRegistration.Type });
    }

    [Fact(DisplayName = nameof(RequiresAdultDeclaration))]
    public async Task RequiresAdultDeclaration()
    {
        using var response = await RegisterAsync(adult: false);
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_ADULT_DECLARATION_REQUIRED");
    }

    [Fact(DisplayName = nameof(RejectsOutdatedTerms))]
    public async Task RejectsOutdatedTerms()
    {
        using var response = await RegisterAsync(terms: "2025-10-01");
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TERMS_VERSION_OUTDATED");
    }

    [Theory(DisplayName = nameof(EnforcesPasswordPolicy))]
    [InlineData("short")]
    [InlineData(Email)]
    [InlineData("CREATOR@EXAMPLE.TEST")]
    public async Task EnforcesPasswordPolicy(string password)
    {
        using var response = await RegisterAsync(password: password);
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_PASSWORD_POLICY");
    }

    [Fact(DisplayName = nameof(ReportsInvalidFields))]
    public async Task ReportsInvalidFields()
    {
        using var response = await fixture.Client.PostAsJsonAsync(RegisterPath, new { role = "admin", email = "plain" }, Cancellation);
        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest, "ACCOUNTS_VALIDATION_ERROR");
        problem.GetProperty("errors").EnumerateObject().Select(error => error.Name)
            .Should().BeEquivalentTo(new[] { "role", "name", "email", "password", "isAdult", "acceptedTermsVersion" });
    }

    [Theory(DisplayName = nameof(AcceptsEmailInsideTheFormat))]
    [InlineData("ordinary+label@example.test")]
    [InlineData("first.o'brien_{x}@sub.example-domain.test")]
    public async Task AcceptsEmailInsideTheFormat(string email)
    {
        using var response = await RegisterAsync(email);
        await AssertAcceptedAsync(response);
        await fixture.DispatchAsync(Cancellation);

        await using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AccountCredential>>();
        (await userManager.FindByEmailAsync(email)).Should().NotBeNull();
        fixture.Mailbox.Messages.Should().ContainSingle().Which.Recipient.Should().Be(email);
    }

    [Theory(DisplayName = nameof(RejectsEmailOutsideTheFormat))]
    [InlineData("\"local@part\"@example.test")]
    [InlineData("two@at@example.test")]
    [InlineData("jo\u00e3o@example.test")]
    [InlineData("creator\u0000@example.test")]
    [InlineData("creator..dots@example.test")]
    [InlineData("Creator <creator@example.test>")]
    [InlineData("creator@example.test\n")]
    public async Task RejectsEmailOutsideTheFormat(string email)
    {
        using var response = await RegisterAsync(email);
        await AssertEmailRejectedAsync(response);

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<Account>().CountAsync(Cancellation)).Should().Be(0);
        (await db.OutboxMessages.CountAsync(Cancellation)).Should().Be(0);
    }

    [Fact(DisplayName = nameof(IdentityAppliesTheSameEmailFormat))]
    public async Task IdentityAppliesTheSameEmailFormat()
    {
        await using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AccountCredential>>();
        var id = Guid.CreateVersion7();

        // The framework's own check accepts this address; only the module's format refuses it.
        var result = await userManager.CreateAsync(
            new AccountCredential { Id = id, UserName = id.ToString("N"), Email = "jo\u00e3o@example.test" });

        result.Errors.Should().ContainSingle().Which.Code.Should().Be(nameof(IdentityErrorDescriber.InvalidEmail));
    }

    [Fact(DisplayName = nameof(IdentityRejectionIsNotAnInternalError))]
    public async Task IdentityRejectionIsNotAnInternalError()
    {
        using var registration = await RegisterAsync();
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        // Force Identity to refuse a write the application accepts, by leaving its copy of the address behind.
        await db.Database.ExecuteSqlRawAsync("UPDATE accounts.accounts SET email = 'moved@example.test'", Cancellation);

        using var response = await RegisterAsync();

        await AssertEmailRejectedAsync(response);
        (await db.Set<Account>().CountAsync(Cancellation)).Should().Be(1);
        (await db.OutboxMessages.CountAsync(Cancellation)).Should().Be(1);
    }

    [Fact(DisplayName = nameof(ReportsInvalidJsonFieldType))]
    public async Task ReportsInvalidJsonFieldType()
    {
        using var content = new StringContent("""{"isAdult":"yes"}""", Encoding.UTF8, "application/json");
        using var response = await fixture.Client.PostAsync(RegisterPath, content, Cancellation);
        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest, "ACCOUNTS_VALIDATION_ERROR");
        problem.GetProperty("errors").TryGetProperty("isAdult", out _).Should().BeTrue();
    }

    [Fact(DisplayName = nameof(ConfirmsEmailOnlyOnce))]
    public async Task ConfirmsEmailOnlyOnce()
    {
        using var registration = await RegisterAsync();
        await fixture.DispatchAsync(Cancellation);
        var token = ReadToken();
        using var confirmation = await ConfirmAsync(token);
        confirmation.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var repeated = await ConfirmAsync(token);
        await AssertProblemAsync(repeated, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED");

        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        (await db.Set<Account>().SingleAsync(Cancellation)).EmailConfirmed.Should().BeTrue();
        var confirmed = await db.OutboxMessages.SingleAsync(message => message.Type == EmailConfirmed.Type, Cancellation);
        confirmed.Payload.Should().NotContain(token).And.NotContain(Email);
    }

    [Fact(DisplayName = nameof(ConcurrentConfirmationConsumesTokenOnce))]
    public async Task ConcurrentConfirmationConsumesTokenOnce()
    {
        using var registration = await RegisterAsync();
        await fixture.DispatchAsync(Cancellation);
        var token = ReadToken();
        var responses = await Task.WhenAll(ConfirmAsync(token), ConfirmAsync(token));
        foreach (var response in responses)
        {
            using (response)
            {
                if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
                {
                    await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED");
                }
            }
        }

        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo(new[] { HttpStatusCode.NoContent, HttpStatusCode.UnprocessableEntity });
    }

    [Fact(DisplayName = nameof(RedeliveryDoesNotReplaceAnEmailedToken))]
    public async Task RedeliveryDoesNotReplaceAnEmailedToken()
    {
        using var registration = await RegisterAsync();
        await fixture.DispatchAsync(Cancellation);
        var token = ReadToken();

        // Simulate losing the outbox acknowledgement after the email receipt committed.
        await using (var scope = fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE accounts.outbox_messages SET processed_on = NULL", Cancellation);
        }

        await fixture.DispatchAsync(Cancellation);
        fixture.Mailbox.Messages.Should().ContainSingle();
        using var confirmation = await ConfirmAsync(token);
        confirmation.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = nameof(RejectsExpiredConfirmation))]
    public async Task RejectsExpiredConfirmation()
    {
        using var registration = await RegisterAsync();
        await fixture.DispatchAsync(Cancellation);
        fixture.Clock.Advance(TimeSpan.FromHours(48));
        using var confirmation = await ConfirmAsync(ReadToken());
        await AssertProblemAsync(confirmation, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED");
    }

    [Fact(DisplayName = nameof(ReplacementInvalidatesPreviousConfirmation))]
    public async Task ReplacementInvalidatesPreviousConfirmation()
    {
        using var registration = await RegisterAsync();
        await fixture.DispatchAsync(Cancellation);
        var firstToken = ReadToken();

        // Simulate a second issuance without depending on the authenticated resend endpoint.
        await using (var scope = fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
            var account = await db.Set<Account>().SingleAsync(Cancellation);
            var next = new AccountCreated(account.Id, account.Role, "password");
            var payload = JsonSerializer.Serialize(next, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            db.OutboxMessages.Add(OutboxMessage.Create(next.EventId, next.EventType, payload, next.OccurredOn, null));
            await db.SaveChangesAsync(Cancellation);
        }

        await fixture.DispatchAsync(Cancellation);
        using var replaced = await ConfirmAsync(firstToken);
        await AssertProblemAsync(replaced, HttpStatusCode.UnprocessableEntity, "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED");
        using var latest = await ConfirmAsync(ReadToken());
        latest.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private Task<HttpResponseMessage> RegisterAsync(
        string email = Email, string password = Password, bool adult = true, string terms = TermsVersion, string role = "creator")
        => fixture.Client.PostAsJsonAsync(
            RegisterPath, new { role, name = "Criador de teste", email, password, isAdult = adult, acceptedTermsVersion = terms }, Cancellation);

    private Task<HttpResponseMessage> ConfirmAsync(string token)
        => fixture.Client.PostAsJsonAsync(ConfirmPath, new { token }, Cancellation);

    private string ReadToken()
    {
        var url = new Uri(fixture.Mailbox.Messages.Last().Text.Split('\n')[^1]);
        return QueryHelpers.ParseQuery(url.Query)["token"].ToString();
    }

    private static async Task AssertAcceptedAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        response.Headers.Location.Should().BeNull();
        (await response.Content.ReadAsByteArrayAsync(Cancellation)).Should().BeEmpty();
    }

    private static async Task AssertEmailRejectedAsync(HttpResponseMessage response)
    {
        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest, "ACCOUNTS_VALIDATION_ERROR");
        problem.GetProperty("errors").EnumerateObject().Select(error => error.Name)
            .Should().BeEquivalentTo(new[] { "email" });
    }

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        body.GetProperty("code").GetString().Should().Be(code);
        body.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        return body;
    }
}
