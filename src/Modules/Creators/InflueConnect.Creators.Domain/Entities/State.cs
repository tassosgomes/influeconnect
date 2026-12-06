namespace InflueConnect.Creators.Domain.Entities;

public sealed class State
{
    public string Code { get; private init; } = null!;
    public string Name { get; private init; } = null!;

    private State()
    {
    }
}
