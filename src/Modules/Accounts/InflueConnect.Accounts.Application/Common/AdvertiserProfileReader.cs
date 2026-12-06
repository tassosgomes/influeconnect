using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.Creators.Contracts;

namespace InflueConnect.Accounts.Application.Common;

public sealed class AdvertiserProfileReader(IAdvertiserSegmentQueries segments, ICreatorsModuleContract regions)
{
    public async Task<AdvertiserProfileOutput> ReadAsync(AdvertiserProfile profile, CancellationToken cancellationToken)
    {
        var segment = await segments.FindAsync(profile.SegmentId, cancellationToken);
        var label = await GetRegionLabelAsync(profile.StateCode, profile.MunicipalityCode, cancellationToken);

        return AdvertiserProfileOutput.FromProfile(
            profile, segment, label ?? (profile.MunicipalityCode is { } city
                ? $"{city} - {profile.StateCode}" : profile.StateCode!));
    }

    public Task<string?> GetRegionLabelAsync(
        string? stateCode, string? municipalityCode, CancellationToken cancellationToken)
        => stateCode is null
            ? Task.FromResult<string?>("Nacional")
            : regions.GetRegionLabelAsync(stateCode, municipalityCode, cancellationToken);
}
