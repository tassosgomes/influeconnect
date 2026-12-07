using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Infra.Storage;

namespace InflueConnect.Creators.Infra.Photos;

public sealed class ShowcasePhotoStorage(S3ObjectStorage storage) : IShowcasePhotoStorage
{
    public string CreateUploadUrl(string key, string contentType, int sizeInBytes, DateTimeOffset expiresAt)
        => Sign(() => storage.SignUpload(key, contentType, sizeInBytes, expiresAt));

    public string CreateReadUrl(string key, DateTimeOffset expiresAt)
        => Sign(() => storage.SignRead(key, expiresAt));

    public Task<byte[]?> ReadAsync(string key, int byteLimit, CancellationToken cancellationToken)
        => InvokeAsync(() => storage.ReadAsync(key, byteLimit, cancellationToken));

    public Task WriteAsync(string key, byte[] webp, CancellationToken cancellationToken)
        => InvokeAsync(() => storage.WriteAsync(key, "image/webp", webp, cancellationToken));

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
        => InvokeAsync(() => storage.DeleteAsync(key, cancellationToken));

    private static string Sign(Func<string> sign)
    {
        try { return sign(); }
        catch (ObjectStorageException) { throw new PhotoStorageException(); }
    }

    private static async Task<T> InvokeAsync<T>(Func<Task<T>> operation)
    {
        try { return await operation(); }
        catch (ObjectStorageException) { throw new PhotoStorageException(); }
    }

    private static async Task InvokeAsync(Func<Task> operation)
    {
        try { await operation(); }
        catch (ObjectStorageException) { throw new PhotoStorageException(); }
    }
}
