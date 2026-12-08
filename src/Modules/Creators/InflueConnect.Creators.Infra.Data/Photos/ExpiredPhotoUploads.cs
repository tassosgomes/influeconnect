using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Photos;

public sealed class ExpiredPhotoUploads(CreatorsDbContext dbContext)
{
    public Task<List<PhotoUpload>> ListAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
        => dbContext.Set<PhotoUpload>().AsNoTracking().Where(upload => upload.ExpiresAt < cutoff)
            .OrderBy(upload => upload.ExpiresAt).ThenBy(upload => upload.Id).Take(100)
            .ToListAsync(cancellationToken);

    public Task<List<PhotoAttempt>> ListAttemptsAsync(Guid uploadId, CancellationToken cancellationToken)
        => dbContext.Set<PhotoAttempt>().AsNoTracking().Where(attempt => attempt.UploadId == uploadId)
            .ToListAsync(cancellationToken);

    public Task<bool> IsActivePhotoAsync(string key, CancellationToken cancellationToken)
        => dbContext.Set<Showcase>().AnyAsync(showcase => showcase.PhotoKey == key, cancellationToken);

    public Task RemoveAsync(Guid uploadId, CancellationToken cancellationToken)
        => dbContext.Set<PhotoUpload>().Where(upload => upload.Id == uploadId).ExecuteDeleteAsync(cancellationToken);
}
