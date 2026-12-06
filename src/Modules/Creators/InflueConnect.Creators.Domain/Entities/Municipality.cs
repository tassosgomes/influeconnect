namespace InflueConnect.Creators.Domain.Entities;

public sealed class Municipality
{
    public string Code { get; private init; } = null!;
    public string StateCode { get; private init; } = null!;
    public string Name { get; private init; } = null!;

    private Municipality()
    {
    }
}
