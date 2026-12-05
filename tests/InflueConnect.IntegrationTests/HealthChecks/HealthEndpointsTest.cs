using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.IntegrationTests.Fixtures;
using Xunit;

namespace InflueConnect.IntegrationTests.HealthChecks;

[Collection(nameof(ApiSmokeTestFixture))]
public sealed class HealthEndpointsTest(ApiSmokeTestFixture fixture)
{
    [Fact(DisplayName = nameof(LiveHealthEndpointReturnsHealthyStatusOnly))]
    [Trait("Integration", "HealthChecks - Smoke")]
    public async Task LiveHealthEndpointReturnsHealthyStatusOnly()
    {
        var response = await fixture.Client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(content);

        json.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
        json.RootElement.EnumerateObject().Should().HaveCount(1);
    }

    [Fact(DisplayName = nameof(ReadyHealthEndpointReturnsHealthyWhenPostgresAndOutboxesAreReady))]
    [Trait("Integration", "HealthChecks - Smoke")]
    public async Task ReadyHealthEndpointReturnsHealthyWhenPostgresAndOutboxesAreReady()
    {
        var response = await fixture.Client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(content);

        json.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
        json.RootElement.EnumerateObject().Should().HaveCount(1);
    }
}
