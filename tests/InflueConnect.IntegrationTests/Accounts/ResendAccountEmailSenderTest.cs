using System.Net;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Email.Delivery;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InflueConnect.IntegrationTests.Accounts;

public sealed class ResendAccountEmailSenderTest
{
    private const string SenderAddress = "InflueConnect <no-reply@influeconnect.test>";
    private const string ApiKey = "re_test_api_key_987654";

    [Fact(DisplayName = nameof(SendsEmailThroughResendClientWithTokenIdempotencyKey))]
    [Trait("Integration", "Accounts - Email")]
    public async Task SendsEmailThroughResendClientWithTokenIdempotencyKey()
    {
        using var handler = new RecordingHttpMessageHandler(_ => CreateJsonResponse(
            HttpStatusCode.OK,
            """{"id":"00000000-0000-0000-0000-000000000001"}"""));
        await using var provider = BuildProvider(handler);

        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IAccountEmailSender>();
        sender.Should().BeOfType<ResendAccountEmailSender>();

        var eventId = Guid.CreateVersion7();
        var tokenId = Guid.CreateVersion7();
        var email = new AccountEmail(
            eventId,
            "creator@example.test",
            "Confirme seu e-mail na InflueConnect",
            "Abra o link: https://app.influeconnect.test/confirmar-email?token=abc",
            tokenId);

        await sender.SendAsync(email, TestContext.Current.CancellationToken);

        handler.Method.Should().Be(HttpMethod.Post);
        handler.RequestUri.Should().NotBeNull();
        handler.RequestUri!.AbsolutePath.Should().EndWith("/emails");
        handler.AuthorizationHeader.Should().Be($"Bearer {ApiKey}");
        handler.IdempotencyKey.Should().Be($"{eventId:N}/{tokenId:N}");
        handler.RequestBody.Should().NotBeNull();

        using var payload = JsonDocument.Parse(handler.RequestBody!);
        payload.RootElement.GetProperty("from").GetString().Should().Be(SenderAddress);
        payload.RootElement.GetProperty("to").EnumerateArray().Select(item => item.GetString())
            .Should().ContainSingle().Which.Should().Be("creator@example.test");
        payload.RootElement.GetProperty("subject").GetString().Should().Be("Confirme seu e-mail na InflueConnect");
        payload.RootElement.GetProperty("text").GetString()
            .Should().Be("Abra o link: https://app.influeconnect.test/confirmar-email?token=abc");
    }

    [Fact(DisplayName = nameof(SendsEmailThroughResendClientWithEventIdempotencyKeyWhenTokenIdIsNull))]
    [Trait("Integration", "Accounts - Email")]
    public async Task SendsEmailThroughResendClientWithEventIdempotencyKeyWhenTokenIdIsNull()
    {
        using var handler = new RecordingHttpMessageHandler(_ => CreateJsonResponse(
            HttpStatusCode.OK,
            """{"id":"00000000-0000-0000-0000-000000000002"}"""));
        await using var provider = BuildProvider(handler);

        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IAccountEmailSender>();
        var eventId = Guid.CreateVersion7();
        var email = new AccountEmail(
            eventId,
            "existing@example.test",
            "Tentativa de cadastro na InflueConnect",
            "Entre em https://app.influeconnect.test/entrar");

        await sender.SendAsync(email, TestContext.Current.CancellationToken);

        handler.IdempotencyKey.Should().Be($"{eventId:N}");
    }

    [Fact(DisplayName = nameof(ConvertsResendFailureWithoutExposingPii))]
    [Trait("Integration", "Accounts - Email")]
    public async Task ConvertsResendFailureWithoutExposingPii()
    {
        const string recipient = "sensitive-person@example.test";
        const string secretToken = "super-secret-confirmation-token";
        using var handler = new RecordingHttpMessageHandler(_ => CreateJsonResponse(
            HttpStatusCode.UnprocessableEntity,
            $$"""{"statusCode":422,"name":"validation_error","message":"Rejected recipient {{recipient}} with {{secretToken}}"}"""));
        await using var provider = BuildProvider(handler);

        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IAccountEmailSender>();
        var email = new AccountEmail(
            Guid.CreateVersion7(),
            recipient,
            "Confirme seu e-mail na InflueConnect",
            $"Token: {secretToken}",
            Guid.CreateVersion7());

        Func<Task> act = () => sender.SendAsync(email, TestContext.Current.CancellationToken);
        var assertion = await act.Should().ThrowAsync<InvalidOperationException>();
        assertion.WithMessage("The email provider rejected the message.");
        assertion.Which.ToString().Should().NotContain(recipient).And.NotContain(secretToken);
        assertion.Which.InnerException.Should().BeNull();
    }

    [Fact(DisplayName = nameof(RetriesTransientResendFailureWithTheSameTokenIdempotencyKey))]
    [Trait("Integration", "Accounts - Hardening Robustness")]
    public async Task RetriesTransientResendFailureWithTheSameTokenIdempotencyKey()
    {
        var eventId = Guid.CreateVersion7();
        var tokenId = Guid.CreateVersion7();
        var keys = new List<string>();
        using var handler = new RecordingHttpMessageHandler(request =>
        {
            keys.Add(request.Headers.GetValues("Idempotency-Key").Single());
            return keys.Count == 1
                ? CreateJsonResponse(HttpStatusCode.ServiceUnavailable, """{"message":"Unavailable"}""")
                : CreateJsonResponse(HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000001"}""");
        });
        await using var provider = BuildProvider(handler);
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<IAccountEmailSender>();

        await sender.SendAsync(new AccountEmail(eventId, "creator@example.test", "Test", "Test body", tokenId),
            TestContext.Current.CancellationToken);

        var expected = $"{eventId:N}/{tokenId:N}";
        keys.Should().Equal(expected, expected);
    }

    private static ServiceProvider BuildProvider(RecordingHttpMessageHandler handler)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:Mode"] = "resend",
                ["Email:From"] = SenderAddress,
                ["Email:ResendApiKey"] = ApiKey
            })
            .Build();

        var services = new ServiceCollection();
        services.AddAccountsEmailDelivery(configuration);
        services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => handler));
        return services.BuildServiceProvider();
    }

    private static HttpResponseMessage CreateJsonResponse(HttpStatusCode statusCode, string json)
        => new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
}
