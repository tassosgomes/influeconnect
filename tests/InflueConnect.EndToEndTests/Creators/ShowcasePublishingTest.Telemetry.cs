using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Creators.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkiaSharp;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

public sealed partial class ShowcasePublishingTest
{
    private const string ShowcasesStartedMetric = "creators.showcases_started";
    private const string ShowcasesPublishedMetric = "creators.showcases_published";
    private const string ShowcasesPausedMetric = "creators.showcases_paused";
    private const string PhotoUploadsMetric = "creators.photo_uploads";

    [Fact(DisplayName = nameof(RecordsStartPublishAndPauseCountersWithExpectedTags))]
    public async Task RecordsStartPublishAndPauseCountersWithExpectedTags()
    {
        using var metrics = new CreatorsMetricRecorder();
        var token = await CreateSessionAsync(start: false, email: Email);
        metrics.Samples(ShowcasesStartedMetric).Should().BeEmpty();

        using var created = await SendAsync(HttpMethod.Post, ShowcasePath, token);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var showcaseId = (await ReadAsync(created)).GetProperty("id").GetGuid().ToString();
        using var duplicate = await SendAsync(HttpMethod.Post, ShowcasePath, token);
        await AssertProblemAsync(duplicate, HttpStatusCode.Conflict, "CREATORS_SHOWCASE_ALREADY_EXISTS");

        metrics.Samples(ShowcasesStartedMetric).Should().ContainSingle()
            .Which.Tags.Should().BeEmpty();

        using var draftPause = await SendAsync(HttpMethod.Post, PausePath, token);
        await AssertProblemAsync(draftPause, HttpStatusCode.UnprocessableEntity, "CREATORS_SHOWCASE_NOT_PUBLISHED");
        using var unconfirmedPublish = await SendAsync(HttpMethod.Post, PublishPath, token);
        await AssertProblemAsync(unconfirmedPublish, HttpStatusCode.Forbidden, "ACCOUNTS_EMAIL_NOT_CONFIRMED");

        await ConfirmEmailAsync();
        using var incompletePublish = await SendAsync(HttpMethod.Post, PublishPath, token);
        await AssertProblemAsync(incompletePublish, HttpStatusCode.UnprocessableEntity, "CREATORS_SHOWCASE_INCOMPLETE");

        await FillAsync(token, followers: 999);
        using var outOfRangePublish = await SendAsync(HttpMethod.Post, PublishPath, token);
        await AssertProblemAsync(outOfRangePublish, HttpStatusCode.UnprocessableEntity, "CREATORS_FOLLOWERS_OUT_OF_RANGE");
        metrics.Samples(ShowcasesPublishedMetric).Should().BeEmpty();
        metrics.Samples(ShowcasesPausedMetric).Should().BeEmpty();

        await SaveAsync("networks", token, new { networks = Networks(32_000) });
        await ChangeAsync(PublishPath, token, "published");
        await ChangeAsync(PublishPath, token, "published");
        await ChangeAsync(PausePath, token, "paused");
        await ChangeAsync(PausePath, token, "paused");
        await ChangeAsync(PublishPath, token, "published");

        using var unconfirmedRange = await UpdateLargestNetworkAsync(token, confirmPause: false);
        await AssertProblemAsync(unconfirmedRange, HttpStatusCode.Conflict, "CREATORS_PAUSE_CONFIRMATION_REQUIRED");
        using var confirmedRange = await UpdateLargestNetworkAsync(token, confirmPause: true);
        confirmedRange.StatusCode.Should().Be(HttpStatusCode.OK);
        using var alreadyPausedRange = await UpdateLargestNetworkAsync(token, confirmPause: true);
        alreadyPausedRange.StatusCode.Should().Be(HttpStatusCode.OK);

        metrics.Samples(ShowcasesPublishedMetric).Select(sample => sample.Tags["kind"])
            .Should().Equal("first", "republish");
        metrics.Samples(ShowcasesPausedMetric).Select(sample => sample.Tags["reason"])
            .Should().Equal("creator", "followers_out_of_range");
        metrics.AssertLowCardinalityAndNoPii(Email, showcaseId, "vitrinedeteste", "Vitrine de teste");
    }

    [Fact(DisplayName = nameof(RecordsPhotoUploadOutcomesForAuthorizeAndApply))]
    public async Task RecordsPhotoUploadOutcomesForAuthorizeAndApply()
    {
        const string uploadPath = ShowcasePath + "/photo-uploads";
        const string photoPath = ShowcasePath + "/photo";
        using var metrics = new CreatorsMetricRecorder();

        var token = await CreateSessionAsync(start: false, email: Email);
        using var noShowcase = await SendAsync(HttpMethod.Post, uploadPath, token,
            JsonContent.Create(new { contentType = "image/jpeg", sizeInBytes = 25 }));
        await AssertProblemAsync(noShowcase, HttpStatusCode.NotFound, "CREATORS_SHOWCASE_NOT_FOUND");

        using var started = await SendAsync(HttpMethod.Post, ShowcasePath, token);
        started.StatusCode.Should().Be(HttpStatusCode.Created);
        var showcaseId = (await ReadAsync(started)).GetProperty("id").GetGuid().ToString();

        using var badFormat = await SendAsync(HttpMethod.Post, uploadPath, token,
            JsonContent.Create(new { contentType = "image/gif", sizeInBytes = 90 }));
        await AssertProblemAsync(badFormat, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_FORMAT_NOT_SUPPORTED");

        using var oversized = await SendAsync(HttpMethod.Post, uploadPath, token,
            JsonContent.Create(new { contentType = "image/jpeg", sizeInBytes = 5_242_881 }));
        await AssertProblemAsync(oversized, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_TOO_LARGE");

        using var missingUpload = await SendAsync(HttpMethod.Put, photoPath, token,
            JsonContent.Create(new { uploadId = Guid.CreateVersion7(), crop = new { x = 0, y = 0, size = 400 } }));
        await AssertProblemAsync(missingUpload, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE");

        var smallUpload = await UploadBytesAsync(token, PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg, 399, 400), "image/jpeg");
        using var invalidCrop = await SendAsync(HttpMethod.Put, photoPath, token,
            JsonContent.Create(new { uploadId = smallUpload.Id, crop = new { x = 0, y = 0, size = 200 } }));
        await AssertProblemAsync(invalidCrop, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_CROP_INVALID");
        using var tooSmall = await SendAsync(HttpMethod.Put, photoPath, token,
            JsonContent.Create(new { uploadId = smallUpload.Id, crop = new { x = 0, y = 0, size = 400 } }));
        await AssertProblemAsync(tooSmall, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_TOO_SMALL");

        var textUpload = await UploadBytesAsync(token, "not an image"u8.ToArray(), "image/jpeg");
        using var corrupted = await SendAsync(HttpMethod.Put, photoPath, token,
            JsonContent.Create(new { uploadId = textUpload.Id, crop = new { x = 0, y = 0, size = 400 } }));
        await AssertProblemAsync(corrupted, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_FORMAT_NOT_SUPPORTED");

        var pixelBomb = await UploadBytesAsync(token, PhotoTestDataGenerator.SolidPng(8000, 7000), "image/png");
        using var tooLarge = await SendAsync(HttpMethod.Put, photoPath, token,
            JsonContent.Create(new { uploadId = pixelBomb.Id, crop = new { x = 0, y = 0, size = 400 } }));
        await AssertProblemAsync(tooLarge, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_TOO_LARGE");

        var validUpload = await UploadBytesAsync(token, PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg), "image/jpeg");
        await SaveAsync("photo", token, new { uploadId = validUpload.Id, crop = new { x = 0, y = 0, size = 400 } });
        using var reused = await SendAsync(HttpMethod.Put, photoPath, token,
            JsonContent.Create(new { uploadId = validUpload.Id, crop = new { x = 0, y = 0, size = 400 } }));
        await AssertProblemAsync(reused, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE");

        var pendingForStorageError = await AuthorizePhotoAsync(token, "image/jpeg", 25);
        await AssertPhotoStorageErrorMetricsAsync(token, pendingForStorageError.Id);

        var recorded = metrics.Samples(PhotoUploadsMetric)
            .Select(sample => (Stage: sample.Tags["stage"], Result: sample.Tags["result"]))
            .ToArray();
        recorded.Should().Equal(
            ("authorize", "showcase_not_found"),
            ("authorize", "unsupported_format"),
            ("authorize", "too_large"),
            ("apply", "unavailable"),
            ("authorize", "success"),
            ("apply", "invalid_crop"),
            ("apply", "too_small"),
            ("authorize", "success"),
            ("apply", "unsupported_format"),
            ("authorize", "success"),
            ("apply", "too_large"),
            ("authorize", "success"),
            ("apply", "success"),
            ("apply", "unavailable"),
            ("authorize", "success"),
            ("authorize", "storage_error"),
            ("apply", "storage_error"));
        metrics.AssertLowCardinalityAndNoPii(Email, showcaseId, validUpload.Id.ToString(), validUpload.Url);
    }

    private async Task<(Guid Id, string Url)> UploadBytesAsync(string token, byte[] image, string mediaType)
    {
        var upload = await AuthorizePhotoAsync(token, mediaType, image.Length);
        using var content = new ByteArrayContent(image);
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        using var sent = await minio.Http.PutAsync(upload.Url, content, Cancellation);
        sent.StatusCode.Should().Be(HttpStatusCode.OK);
        return upload;
    }

    private async Task<(Guid Id, string Url)> AuthorizePhotoAsync(string token, string mediaType, int sizeInBytes)
    {
        using var response = await SendAsync(HttpMethod.Post, ShowcasePath + "/photo-uploads", token,
            JsonContent.Create(new { contentType = mediaType, sizeInBytes }));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var payload = await ReadAsync(response);
        return (payload.GetProperty("uploadId").GetGuid(), payload.GetProperty("uploadUrl").GetString()!);
    }

    private async Task AssertPhotoStorageErrorMetricsAsync(string token, Guid uploadId)
    {
        await using var failingFactory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IShowcasePhotoStorage>(new FailingPhotoStorage()))));
        using var failingClient = failingFactory.CreateClient();

        using var authRequest = new HttpRequestMessage(HttpMethod.Post, ShowcasePath + "/photo-uploads")
        {
            Content = JsonContent.Create(new { contentType = "image/jpeg", sizeInBytes = 25 })
        };
        authRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var authFailed = await failingClient.SendAsync(authRequest, Cancellation);
        authFailed.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        using var applyRequest = new HttpRequestMessage(HttpMethod.Put, ShowcasePath + "/photo")
        {
            Content = JsonContent.Create(new { uploadId, crop = new { x = 0, y = 0, size = 400 } })
        };
        applyRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var applyFailed = await failingClient.SendAsync(applyRequest, Cancellation);
        applyFailed.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    private sealed class FailingPhotoStorage : IShowcasePhotoStorage
    {
        public string CreateUploadUrl(string key, string contentType, int sizeInBytes, DateTimeOffset expiresAt)
            => throw new PhotoStorageException();

        public string CreateReadUrl(string key, DateTimeOffset expiresAt)
            => throw new PhotoStorageException();

        public Task<byte[]?> ReadAsync(string key, int byteLimit, CancellationToken cancellationToken)
            => throw new PhotoStorageException();

        public Task WriteAsync(string key, byte[] webp, CancellationToken cancellationToken)
            => throw new PhotoStorageException();

        public Task DeleteAsync(string key, CancellationToken cancellationToken)
            => throw new PhotoStorageException();
    }
}
