using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.ValueObjects;

public sealed record ShowcaseMediaKit(IReadOnlyList<ShowcaseWork> Works, ShowcaseAudience? Audience)
{
    private const int MaxWorks = 6;

    internal static Result<ShowcaseMediaKit?> Create(
        IReadOnlyList<ShowcaseWorkInput?>? works, ShowcaseAudience? audience)
    {
        if (works is null || works.Count > MaxWorks)
        {
            return Result.Failure<ShowcaseMediaKit?>(Error.Validation(
                "CREATORS_VALIDATION_ERROR", "The work list is invalid.") with
            {
                Errors = new Dictionary<string, string[]>
                {
                    ["works"] = [$"Adicione até {MaxWorks} trabalhos. Para incluir outro, troque um dos atuais."]
                }
            });
        }

        var validatedWorks = new ShowcaseWork[works.Count];
        for (var index = 0; index < works.Count; index++)
        {
            var work = ShowcaseWork.Create(works[index], index);
            if (work.IsFailure)
            {
                return Result.Failure<ShowcaseMediaKit?>(work.Error);
            }

            validatedWorks[index] = work.Value;
        }

        var validatedAudience = audience?.Normalize() ?? Result.Success<ShowcaseAudience?>(null);
        if (validatedAudience.IsFailure)
        {
            return Result.Failure<ShowcaseMediaKit?>(validatedAudience.Error);
        }

        return Result.Success<ShowcaseMediaKit?>(validatedWorks.Length == 0 && validatedAudience.Value is null
            ? null : new(Array.AsReadOnly(validatedWorks), validatedAudience.Value));
    }

    internal bool Matches(ShowcaseMediaKit other)
    {
        if (!Works.SequenceEqual(other.Works))
        {
            return false;
        }

        if (Audience is null || other.Audience is null)
        {
            return Audience is null && other.Audience is null;
        }

        return Audience.PredominantGender == other.Audience.PredominantGender
            && Audience.AgeRanges.SequenceEqual(other.Audience.AgeRanges)
            && Audience.MunicipalityCodes.SequenceEqual(other.Audience.MunicipalityCodes);
    }
}
