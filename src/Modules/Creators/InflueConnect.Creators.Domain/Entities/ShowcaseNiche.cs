namespace InflueConnect.Creators.Domain.Entities;

public sealed class ShowcaseNiche
{
    private ShowcaseNiche() { }

    public string NicheId { get; private init; } = null!;

    internal static ShowcaseNiche Create(string nicheId) => new() { NicheId = nicheId };
}
