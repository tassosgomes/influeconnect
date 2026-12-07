namespace InflueConnect.Creators.Application.UseCases.Showcases.CreatePhotoUpload;

public sealed record PhotoUploadOutput(
    Guid UploadId, string UploadUrl, IReadOnlyDictionary<string, string> Headers, DateTimeOffset ExpiresAt);
