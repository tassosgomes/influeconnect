using System.Globalization;
using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using OpenTelemetry;

namespace InflueConnect.Infra.Storage;

public sealed class S3ObjectStorage : IDisposable
{
    private readonly string _bucket;
    private readonly Protocol _signingProtocol;
    private readonly bool _internalUsesTls;
    private readonly AmazonS3Client _internalClient;
    private readonly AmazonS3Client _signer;

    public S3ObjectStorage(IOptions<StorageOptions> options)
    {
        var settings = options.Value;
        _bucket = settings.Bucket;
        _internalUsesTls = new Uri(settings.Endpoint).Scheme == "https";
        _signingProtocol = new Uri(settings.PublicEndpoint).Scheme == "http" ? Protocol.HTTP : Protocol.HTTPS;
        _internalClient = CreateClient(settings, settings.Endpoint);
        _signer = CreateClient(settings, settings.PublicEndpoint);
    }

    public string SignRead(string key, DateTimeOffset expiresAt) => Sign(CreateRequest(key, expiresAt, HttpVerb.GET));

    public string SignUpload(string key, string contentType, int sizeInBytes, DateTimeOffset expiresAt)
    {
        var request = CreateRequest(key, expiresAt, HttpVerb.PUT);
        request.Headers["Content-Type"] = contentType;
        request.Headers["Content-Length"] = sizeInBytes.ToString(CultureInfo.InvariantCulture);
        return Sign(request);
    }

    public async Task<byte[]?> ReadAsync(string key, int byteLimit, CancellationToken cancellationToken)
    {
        using var instrumentation = SuppressInstrumentationScope.Begin();
        using var timeout = CreateTimeout(cancellationToken);
        try
        {
            using var response = await _internalClient.GetObjectAsync(_bucket, key, timeout.Token);
            var length = (int)Math.Clamp(response.ContentLength, 0, byteLimit);
            var data = new byte[length];
            var count = await response.ResponseStream.ReadAtLeastAsync(data, length, false, timeout.Token);
            return count == length ? data : data[..count];
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception ex) when (IsStorageFailure(ex, cancellationToken))
        {
            throw new ObjectStorageException();
        }
    }

    public async Task WriteAsync(string key, string contentType, byte[] bytes, CancellationToken cancellationToken)
    {
        using var data = new MemoryStream(bytes, writable: false);
        await SendAsync(token => _internalClient.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = data,
            ContentType = contentType,
            UseChunkEncoding = false,
            DisablePayloadSigning = _internalUsesTls,
            DisableDefaultChecksumValidation = _internalUsesTls
        }, token), cancellationToken);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
        => SendAsync(token => _internalClient.DeleteObjectAsync(_bucket, key, token), cancellationToken);

    public void Dispose()
    {
        _internalClient.Dispose();
        _signer.Dispose();
    }

    private GetPreSignedUrlRequest CreateRequest(string key, DateTimeOffset expiresAt, HttpVerb verb) => new()
    {
        BucketName = _bucket,
        Key = key,
        Verb = verb,
        Protocol = _signingProtocol,
        Expires = expiresAt.UtcDateTime
    };

    private string Sign(GetPreSignedUrlRequest request)
    {
        try
        {
            return _signer.GetPreSignedURL(request);
        }
        catch (AmazonClientException)
        {
            throw new ObjectStorageException();
        }
    }

    private static async Task SendAsync(Func<CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        using var instrumentation = SuppressInstrumentationScope.Begin();
        using var timeout = CreateTimeout(cancellationToken);
        try
        {
            await send(timeout.Token);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound && ex.ErrorCode == "NoSuchKey")
        {
            // Deleting a key that is already gone is idempotent.
        }
        catch (Exception ex) when (IsStorageFailure(ex, cancellationToken))
        {
            throw new ObjectStorageException();
        }
    }

    private static bool IsStorageFailure(Exception exception, CancellationToken cancellationToken)
        => exception is AmazonServiceException or AmazonClientException or HttpRequestException or IOException
            || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested;

    private static CancellationTokenSource CreateTimeout(CancellationToken cancellationToken)
    {
        var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        return timeout;
    }

    private static AmazonS3Client CreateClient(StorageOptions settings, string endpoint) => new(
        settings.AccessKey, settings.SecretKey, new AmazonS3Config
        {
            ServiceURL = endpoint,
            AuthenticationRegion = settings.Region,
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        });
}
