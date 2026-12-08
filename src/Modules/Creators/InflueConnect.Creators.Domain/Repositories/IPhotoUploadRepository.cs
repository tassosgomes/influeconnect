using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Domain.Repositories;

public interface IPhotoUploadRepository
{
    void Add(PhotoUpload upload);
    void AddAttempt(PhotoAttempt attempt);
    Task<PhotoUpload?> FindAsync(Guid showcaseId, Guid uploadId, CancellationToken cancellationToken);
    Task<PhotoUpload?> FindForUpdateAsync(Guid showcaseId, Guid uploadId, CancellationToken cancellationToken);
}
