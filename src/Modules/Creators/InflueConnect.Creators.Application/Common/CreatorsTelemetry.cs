using System.Diagnostics.Metrics;
using InflueConnect.SharedKernel.Observability;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.Common;

internal static class CreatorsTelemetry
{
    public const string ShowcasesStartedMetric = "creators.showcases_started";
    public const string ShowcasesPublishedMetric = "creators.showcases_published";
    public const string ShowcasesPausedMetric = "creators.showcases_paused";
    public const string PhotoUploadsMetric = "creators.photo_uploads";

    public const string CreatorPauseReason = "creator";
    public const string FollowersOutOfRangePauseReason = "followers_out_of_range";

    public const string AuthorizeStage = "authorize";
    public const string ApplyStage = "apply";
    public const string SuccessResult = "success";
    public const string StorageErrorResult = "storage_error";

    private static readonly Counter<long> ShowcasesStarted =
        InflueConnectTelemetry.Meter.CreateCounter<long>(ShowcasesStartedMetric, "{showcase}");

    private static readonly Counter<long> ShowcasesPublished =
        InflueConnectTelemetry.Meter.CreateCounter<long>(ShowcasesPublishedMetric, "{showcase}");

    private static readonly Counter<long> ShowcasesPaused =
        InflueConnectTelemetry.Meter.CreateCounter<long>(ShowcasesPausedMetric, "{showcase}");

    private static readonly Counter<long> PhotoUploads =
        InflueConnectTelemetry.Meter.CreateCounter<long>(PhotoUploadsMetric, "{upload}");

    public static void RecordShowcaseStarted() => ShowcasesStarted.Add(1);

    public static void RecordShowcasePublished(bool isFirstPublication)
        => ShowcasesPublished.Add(1,
            new KeyValuePair<string, object?>("kind", isFirstPublication ? "first" : "republish"));

    public static void RecordShowcasePaused(string reason)
        => ShowcasesPaused.Add(1, new KeyValuePair<string, object?>("reason", reason));

    public static void RecordPhotoUpload(string stage, string result)
        => PhotoUploads.Add(1,
            new KeyValuePair<string, object?>("stage", stage),
            new KeyValuePair<string, object?>("result", result));

    public static void RecordPhotoUploadError(string stage, Error error)
        => RecordPhotoUpload(stage, MapPhotoErrorResult(error));

    private static string MapPhotoErrorResult(Error error) => error.Code switch
    {
        "CREATORS_PHOTO_FORMAT_NOT_SUPPORTED" => "unsupported_format",
        "CREATORS_PHOTO_TOO_LARGE" => "too_large",
        "CREATORS_PHOTO_TOO_SMALL" => "too_small",
        "CREATORS_PHOTO_CROP_INVALID" => "invalid_crop",
        "CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE" => "unavailable",
        "CREATORS_VALIDATION_ERROR" => "validation_error",
        "CREATORS_SHOWCASE_NOT_FOUND" => "showcase_not_found",
        _ => "rejected"
    };
}
