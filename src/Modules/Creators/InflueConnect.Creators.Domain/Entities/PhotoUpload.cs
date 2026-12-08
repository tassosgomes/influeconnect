namespace InflueConnect.Creators.Domain.Entities;

public sealed class PhotoUpload
{
    private PhotoUpload() { }

    public Guid Id { get; private set; }
    public Guid ShowcaseId { get; private set; }
    public string ContentType { get; private set; } = "";
    public int SizeInBytes { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public string Key => $"uploads/{Id:N}";

    public static PhotoUpload Create(Guid showcaseId, string contentType, int sizeInBytes, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        ShowcaseId = showcaseId,
        ContentType = contentType,
        SizeInBytes = sizeInBytes,
        ExpiresAt = now.AddMinutes(10)
    };

    public bool IsAvailable(DateTimeOffset now) => UsedAt is null && ExpiresAt > now;

    public void MarkUsed(DateTimeOffset now) => UsedAt = now;
}
