using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Infra.Data.Photos;

namespace InflueConnect.Creators.Infra.Photos.Cleanup;

public sealed class PhotoCleanup(
    PhotoDeletionQueue queue, ExpiredPhotoUploads uploads, IShowcasePhotoStorage storage)
{
    public async Task DeleteReplacedAsync(CancellationToken cancellationToken)
    {
        foreach (var key in await queue.ListAsync(cancellationToken))
        {
            await DeleteIfInactiveAsync(key, cancellationToken);
            await queue.RemoveAsync(key, cancellationToken);
        }
    }

    public async Task DeleteExpiredAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        while (true)
        {
            var expired = await uploads.ListAsync(cutoff, cancellationToken);
            if (expired.Count == 0)
            {
                return;
            }

            foreach (var upload in expired)
            {
                var attempts = await uploads.ListAttemptsAsync(upload.Id, cancellationToken);
                foreach (var attempt in attempts)
                {
                    await DeleteIfInactiveAsync(attempt.Key, cancellationToken);
                }

                await storage.DeleteAsync(upload.Key, cancellationToken);
                await uploads.RemoveAsync(upload.Id, cancellationToken);
            }
        }
    }

    private async Task DeleteIfInactiveAsync(string key, CancellationToken cancellationToken)
    {
        if (!await uploads.IsActivePhotoAsync(key, cancellationToken))
        {
            await storage.DeleteAsync(key, cancellationToken);
        }
    }
}
