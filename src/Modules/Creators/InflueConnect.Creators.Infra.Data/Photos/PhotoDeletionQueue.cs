using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Photos;

public sealed class PhotoDeletionQueue(CreatorsDbContext dbContext)
    : IIntegrationEventHandler<ShowcasePhotoReplaced>
{
    // The outbox dispatcher holds its own transaction, so record work here and contact S3 only after dispatch.
    public async Task HandleAsync(ShowcasePhotoReplaced integrationEvent, CancellationToken cancellationToken)
    {
        await EnqueueAsync(integrationEvent.UploadKey, cancellationToken);
        if (integrationEvent.PreviousKey is { } previousKey)
        {
            await EnqueueAsync(previousKey, cancellationToken);
        }
    }

    public Task<List<string>> ListAsync(CancellationToken cancellationToken)
        => dbContext.Set<PhotoDeletion>().OrderBy(item => item.Key).Select(item => item.Key)
            .Take(100).ToListAsync(cancellationToken);

    public Task RemoveAsync(string key, CancellationToken cancellationToken)
        => dbContext.Set<PhotoDeletion>().Where(item => item.Key == key).ExecuteDeleteAsync(cancellationToken);

    private Task EnqueueAsync(string key, CancellationToken cancellationToken)
        => dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO creators.photo_deletions (object_key) VALUES ({key}) ON CONFLICT DO NOTHING",
            cancellationToken);
}
