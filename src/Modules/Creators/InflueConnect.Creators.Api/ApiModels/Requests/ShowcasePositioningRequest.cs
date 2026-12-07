namespace InflueConnect.Creators.Api.ApiModels.Requests;

internal sealed record ShowcasePositioningRequest(
    string? MunicipalityCode, IReadOnlyList<string?>? NicheIds, string? MainNicheId);
