using InflueConnect.Creators.Contracts.Events;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.Entities;

public sealed partial class Showcase
{
    private const string Published = "published";
    private const string Paused = "paused";

    public DateTimeOffset? FirstPublishedAt { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }

    public Result<bool> Publish(DateTimeOffset now)
    {
        if (Status == Published)
        {
            return Result.Success(false);
        }

        var missing = Missing;
        if (missing.Count != 0)
        {
            return Result.Failure<bool>(Error.BusinessRule(
                "CREATORS_SHOWCASE_INCOMPLETE", "Complete the missing items before publishing.") with { Missing = missing });
        }

        if (!FollowersInRange)
        {
            return Result.Failure<bool>(Error.BusinessRule(
                "CREATORS_FOLLOWERS_OUT_OF_RANGE", "The largest network is outside the accepted follower range."));
        }

        Status = Published;
        FirstPublishedAt ??= now;
        PublishedAt = now;
        UpdatedAt = now;
        RaiseEvent(new ShowcasePublished(Id, AccountId));
        return Result.Success(true);
    }

    public Result<bool> Pause(DateTimeOffset now)
    {
        if (Status == Paused)
        {
            return Result.Success(false);
        }

        if (Status != Published)
        {
            return Result.Failure<bool>(Error.BusinessRule(
                "CREATORS_SHOWCASE_NOT_PUBLISHED", "The showcase has not been published."));
        }

        Status = Paused;
        UpdatedAt = now;
        RaiseEvent(new ShowcasePaused(Id, AccountId));
        return Result.Success(true);
    }

    private void RecordEdit(DateTimeOffset now)
    {
        UpdatedAt = now;
        if (Status == Published)
        {
            RaiseEvent(new ShowcaseUpdated(Id, AccountId));
        }
    }
}
