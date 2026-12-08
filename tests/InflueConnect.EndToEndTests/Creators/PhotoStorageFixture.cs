using Amazon.S3;
using Amazon.S3.Model;
using InflueConnect.Tests.Common;
using Testcontainers.Minio;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

public sealed class PhotoStorageFixture : IAsyncLifetime
{
    private readonly MinioContainer _minio = new MinioBuilder(
            "ghcr.io/coollabsio/minio:RELEASE.2025-10-15T17-29-55Z")
        .WithUsername(StorageTestSettings.AccessKey)
        .WithPassword(StorageTestSettings.SecretKey)
        .Build();

    public string Endpoint => _minio.GetConnectionString();
    public HttpClient Http { get; } = new() { Timeout = TimeSpan.FromSeconds(15) };

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await _minio.StartAsync(cancellationToken);
        using var client = new AmazonS3Client(StorageTestSettings.AccessKey, StorageTestSettings.SecretKey,
            new AmazonS3Config
            {
                ServiceURL = Endpoint,
                ForcePathStyle = true,
                AuthenticationRegion = StorageTestSettings.Region
            });
        await client.PutBucketAsync(new PutBucketRequest { BucketName = StorageTestSettings.Bucket }, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await _minio.DisposeAsync();
    }
}
