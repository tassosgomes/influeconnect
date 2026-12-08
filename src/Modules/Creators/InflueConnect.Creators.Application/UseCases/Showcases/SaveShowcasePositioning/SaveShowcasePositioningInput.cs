namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcasePositioning;

public sealed record SaveShowcasePositioningInput(
    Guid AccountId, string? MunicipalityCode, IReadOnlyList<string?>? NicheIds, string? MainNicheId);
