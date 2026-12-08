using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.Interfaces;

public static class ShowcasePhotoRules
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MinimumSide = 400;
    public const int MaximumOutputSide = 1080;
    public const long MaximumPixels = 50_000_000;

    public static bool Supports(string contentType) => contentType is "image/jpeg" or "image/png" or "image/webp";

    public static readonly Error TooLarge =
        Error.BusinessRule("CREATORS_PHOTO_TOO_LARGE", "The photo exceeds its size limit.");
    public static readonly Error Unsupported =
        Error.BusinessRule("CREATORS_PHOTO_FORMAT_NOT_SUPPORTED", "The photo format is not supported.");
    public static readonly Error TooSmall =
        Error.BusinessRule("CREATORS_PHOTO_TOO_SMALL", "The photo must be at least 400 × 400 pixels.");
    public static readonly Error Unavailable =
        Error.BusinessRule("CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE", "The photo upload is not available.");
    public static readonly Error InvalidCrop =
        Error.BusinessRule("CREATORS_PHOTO_CROP_INVALID", "The crop is too small or extends beyond the photo.");
}
