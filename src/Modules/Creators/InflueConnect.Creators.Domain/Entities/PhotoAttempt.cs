namespace InflueConnect.Creators.Domain.Entities;

public sealed class PhotoAttempt
{
    private PhotoAttempt() { }

    public Guid Id { get; private set; }
    public Guid UploadId { get; private set; }
    public string Key => $"creators/photos/{UploadId:N}/{Id:N}.webp";

    public static PhotoAttempt Create(Guid uploadId) => new()
    {
        Id = Guid.CreateVersion7(),
        UploadId = uploadId
    };
}
