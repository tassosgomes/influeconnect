namespace InflueConnect.Accounts.Domain.Entities;

public sealed class AdvertiserSegment
{
    public const int IdMaxLength = 64;

    public string Id { get; private init; } = null!;
    public string Name { get; private init; } = null!;
    public bool IsActive { get; private init; }

    private AdvertiserSegment()
    {
    }
}
