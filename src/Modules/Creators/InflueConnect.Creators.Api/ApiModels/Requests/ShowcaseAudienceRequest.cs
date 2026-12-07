namespace InflueConnect.Creators.Api.ApiModels.Requests;

internal sealed record ShowcaseAudienceRequest
{
    public IReadOnlyList<string> AgeRanges { get; init; } = [];
    public string? PredominantGender { get; init; }
    public IReadOnlyList<string> MunicipalityCodes { get; init; } = [];
}
