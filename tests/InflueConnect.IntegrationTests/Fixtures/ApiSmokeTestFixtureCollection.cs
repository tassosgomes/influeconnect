using Xunit;

namespace InflueConnect.IntegrationTests.Fixtures;

[CollectionDefinition(nameof(ApiSmokeTestFixture))]
public sealed class ApiSmokeTestFixtureCollection : ICollectionFixture<ApiSmokeTestFixture>;
