namespace InflueConnect.Accounts.Domain.ValueObjects;

public sealed class AdvertiserProfile
{
    public string SegmentId { get; private init; } = null!;
    public string Scope { get; private init; } = null!;
    public string? StateCode { get; private init; }
    public string? MunicipalityCode { get; private init; }

    private AdvertiserProfile()
    {
    }

    internal static AdvertiserProfile Create(string segmentId, TargetRegion region) => new()
    {
        SegmentId = segmentId,
        Scope = region.Scope,
        StateCode = region.StateCode,
        MunicipalityCode = region.MunicipalityCode
    };
}
