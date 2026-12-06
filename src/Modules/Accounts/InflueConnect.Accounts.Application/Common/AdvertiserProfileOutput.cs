using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.ValueObjects;

namespace InflueConnect.Accounts.Application.Common;

public sealed record AdvertiserProfileOutput(AdvertiserSegmentOption Segment, TargetRegionOutput TargetRegion)
{
    public static AdvertiserProfileOutput FromProfile(
        AdvertiserProfile profile, AdvertiserSegmentOption segment, string label)
        => new(segment, new(profile.Scope, profile.StateCode, profile.MunicipalityCode, label));
}
