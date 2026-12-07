using System.Text.RegularExpressions;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.ValueObjects;

public sealed partial class ShowcasePositioning
{
    private ShowcasePositioning(string municipalityCode, IReadOnlyList<string> nicheIds, string mainNicheId)
    {
        MunicipalityCode = municipalityCode;
        NicheIds = nicheIds;
        MainNicheId = mainNicheId;
    }

    public string MunicipalityCode { get; }
    public IReadOnlyList<string> NicheIds { get; }
    internal string MainNicheId { get; }

    public static Result<ShowcasePositioning> Create(
        string? municipalityCode, IReadOnlyList<string?>? nicheIds, string? mainNicheId)
    {
        if (municipalityCode is null || !MunicipalityCodePattern().IsMatch(municipalityCode))
        {
            return ValidationError("municipalityCode", "Escolha uma cidade.");
        }

        if (nicheIds is not { Count: >= 1 and <= 3 }
            || nicheIds.Any(id => id is null || id.Length > 64 || !NicheIdPattern().IsMatch(id))
            || nicheIds.Distinct(StringComparer.Ordinal).Count() != nicheIds.Count)
        {
            return ValidationError("nicheIds", "Escolha de um a três nichos diferentes.");
        }

        if (mainNicheId is not null && !nicheIds.Contains(mainNicheId, StringComparer.Ordinal))
        {
            return ValidationError("mainNicheId", "Escolha o principal entre os nichos selecionados.");
        }

        if (mainNicheId is null && nicheIds.Count > 1)
        {
            return Result.Failure<ShowcasePositioning>(
                Error.BusinessRule("CREATORS_MAIN_NICHE_REQUIRED", "Choose the main niche."));
        }

        var ids = Array.AsReadOnly(nicheIds.Select(id => id!).ToArray());
        return Result.Success(new ShowcasePositioning(municipalityCode, ids, mainNicheId ?? ids[0]));
    }

    private static Result<ShowcasePositioning> ValidationError(string field, string message)
        => Result.Failure<ShowcasePositioning>(
            Error.Validation("CREATORS_VALIDATION_ERROR", "One or more positioning fields are invalid.") with
            {
                Errors = new Dictionary<string, string[]> { [field] = [message] }
            });

    [GeneratedRegex(@"\A[0-9]{7}\z")]
    private static partial Regex MunicipalityCodePattern();

    [GeneratedRegex(@"\A[a-z0-9-]+\z")]
    private static partial Regex NicheIdPattern();
}
