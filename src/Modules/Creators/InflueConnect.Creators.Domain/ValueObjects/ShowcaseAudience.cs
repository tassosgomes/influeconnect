using System.Text.RegularExpressions;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.ValueObjects;

public sealed partial record ShowcaseAudience(
    IReadOnlyList<string> AgeRanges, string? PredominantGender, IReadOnlyList<string> MunicipalityCodes)
{
    internal Result<ShowcaseAudience?> Normalize()
    {
        var errors = new Dictionary<string, string[]>();
        if (AgeRanges is null || AgeRanges.Count > 2 || AgeRanges.Distinct(StringComparer.Ordinal).Count() != AgeRanges.Count
            || AgeRanges.Any(age => age is not ("13-17" or "18-24" or "25-34" or "35-44" or "45-54" or "55+")))
        {
            errors["audience.ageRanges"] = ["Escolha até duas faixas etárias diferentes."];
        }

        if (PredominantGender is not (null or "women" or "men" or "balanced"))
        {
            errors["audience.predominantGender"] = ["Escolha um gênero predominante da lista."];
        }

        if (MunicipalityCodes is null || MunicipalityCodes.Count > 3
            || MunicipalityCodes.Distinct(StringComparer.Ordinal).Count() != MunicipalityCodes.Count
            || MunicipalityCodes.Any(code => code is null || !MunicipalityCodePattern().IsMatch(code)))
        {
            errors["audience.municipalityCodes"] = ["Escolha até três cidades diferentes da lista."];
        }

        if (errors.Count > 0)
        {
            return Result.Failure<ShowcaseAudience?>(Error.Validation(
                "CREATORS_VALIDATION_ERROR", "One or more audience fields are invalid.") with { Errors = errors });
        }

        return Result.Success<ShowcaseAudience?>(
            AgeRanges!.Count == 0 && PredominantGender is null && MunicipalityCodes!.Count == 0
                ? null
                : new(Array.AsReadOnly(AgeRanges.ToArray()), PredominantGender,
                    Array.AsReadOnly(MunicipalityCodes!.ToArray())));
    }

    [GeneratedRegex(@"\A[0-9]{7}\z")]
    private static partial Regex MunicipalityCodePattern();
}
