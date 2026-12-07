using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.Entities;

public sealed partial class Showcase
{
    public ShowcaseMediaKit? MediaKit { get; private set; }

    public Result<bool> SaveMediaKit(
        IReadOnlyList<ShowcaseWorkInput?>? works, ShowcaseAudience? audience, DateTimeOffset now)
    {
        var result = ShowcaseMediaKit.Create(works, audience);
        if (result.IsFailure)
        {
            return Result.Failure<bool>(result.Error);
        }

        if (ValidatePublishedMinimum(Minimum) is { } error)
        {
            return Result.Failure<bool>(error);
        }

        var replacement = result.Value;
        if (replacement is null ? MediaKit is null : MediaKit?.Matches(replacement) == true)
        {
            return Result.Success(false);
        }

        MediaKit = replacement;
        RecordEdit(now);
        return Result.Success(true);
    }
}
