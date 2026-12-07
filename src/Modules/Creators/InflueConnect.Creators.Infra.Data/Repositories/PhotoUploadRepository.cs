using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Repositories;

public sealed class PhotoUploadRepository(CreatorsDbContext dbContext) : IPhotoUploadRepository
{
    public void Add(PhotoUpload upload) => dbContext.Set<PhotoUpload>().Add(upload);

    public void AddAttempt(PhotoAttempt attempt) => dbContext.Set<PhotoAttempt>().Add(attempt);

    public Task<PhotoUpload?> FindAsync(Guid showcaseId, Guid uploadId, CancellationToken cancellationToken)
        => FindAsync(dbContext.Set<PhotoUpload>().AsNoTracking(), showcaseId, uploadId, cancellationToken);

    public Task<PhotoUpload?> FindForUpdateAsync(Guid showcaseId, Guid uploadId, CancellationToken cancellationToken)
        => FindAsync(dbContext.Set<PhotoUpload>(), showcaseId, uploadId, cancellationToken);

    private static Task<PhotoUpload?> FindAsync(
        IQueryable<PhotoUpload> uploads, Guid showcaseId, Guid uploadId, CancellationToken cancellationToken)
        => uploads.SingleOrDefaultAsync(
            upload => upload.Id == uploadId && upload.ShowcaseId == showcaseId, cancellationToken);
}
