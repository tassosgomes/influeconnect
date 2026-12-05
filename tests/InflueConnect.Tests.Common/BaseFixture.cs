using Bogus;

namespace InflueConnect.Tests.Common;

public abstract class BaseFixture
{
    protected Faker Faker { get; } = new("pt_BR");
}
