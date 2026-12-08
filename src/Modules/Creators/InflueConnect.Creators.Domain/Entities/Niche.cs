namespace InflueConnect.Creators.Domain.Entities;

public sealed class Niche
{
    private Niche() { }

    public string Id { get; private init; } = null!;
    public string Name { get; private init; } = null!;
    public int DisplayOrder { get; private init; }
    public bool IsActive { get; private init; }
}
