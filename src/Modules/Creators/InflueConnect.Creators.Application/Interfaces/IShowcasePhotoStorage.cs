namespace InflueConnect.Creators.Application.Interfaces;

public interface IShowcasePhotoStorage
{
    string CreateUploadUrl(string key, string contentType, int sizeInBytes, DateTimeOffset expiresAt);
    string CreateReadUrl(string key, DateTimeOffset expiresAt);
    Task<byte[]?> ReadAsync(string key, int byteLimit, CancellationToken cancellationToken);
    Task WriteAsync(string key, byte[] webp, CancellationToken cancellationToken);
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
