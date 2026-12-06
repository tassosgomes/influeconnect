using Xunit;

namespace InflueConnect.EndToEndTests.Accounts;

[CollectionDefinition(Name)]
public sealed class RegistrationTestCollection : ICollectionFixture<RegistrationTestFixture>
{
    public const string Name = "Accounts - Register";
}
