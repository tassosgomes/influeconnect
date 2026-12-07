using InflueConnect.Creators.Application.Interfaces;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record ShowcaseAudienceOutput(
    IReadOnlyList<string> AgeRanges, string? PredominantGender, IReadOnlyList<MunicipalityOption> Municipalities);
