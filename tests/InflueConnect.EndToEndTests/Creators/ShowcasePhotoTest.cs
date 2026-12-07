using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using InflueConnect.Creators.Api.Extensions;
using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.Creators.Infra.Data.Photos;
using InflueConnect.Creators.Infra.Photos;
using InflueConnect.Creators.Infra.Photos.Cleanup;
using InflueConnect.EndToEndTests.Accounts;
using InflueConnect.Infra.Persistence.Outbox;
using InflueConnect.Infra.Storage;
using InflueConnect.SharedKernel.Application;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkiaSharp;
using Xunit;

namespace InflueConnect.EndToEndTests.Creators;

[Collection(RegistrationTestCollection.Name)]
[Trait("EndToEnd", "Creators - Photo")]
public sealed class ShowcasePhotoTest(RegistrationTestFixture fixture, PhotoStorageFixture minio)
    : ShowcaseEditingTestBase(fixture), IClassFixture<PhotoStorageFixture>
{
    private const string UploadPath = ShowcasePath + "/photo-uploads";
    private const string PhotoPath = ShowcasePath + "/photo";
    private const string Jpeg = "image/jpeg";
    private const string Png = "image/png";
    private const string Webp = "image/webp";
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private WebApplicationFactory<Program>? _factory;
    private HttpClient? _client;
    private ShowcasePhotoProcessor? _processor;
    private PhotoProcessingPause? _pause;
    protected override HttpClient ShowcaseClient => _client!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Fixture.Clock.UseCurrentTime();
        _factory = Fixture.WithPhotoStorage(minio.Endpoint, services =>
        {
            services.AddScoped<PhotoDeletionQueue>();
            services.AddScoped<ExpiredPhotoUploads>();
            services.AddScoped<PhotoCleanup>();
            services.AddScoped<IIntegrationEventHandler<ShowcasePhotoReplaced>, PhotoDeletionQueue>();
        });
        _client = _factory.CreateClient();
        _factory.Services.GetRequiredService<IntegrationEventRegistry>().RegisterCreatorsEvents();
    }

    public override async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
        _processor?.Dispose();
    }

    [Theory(DisplayName = nameof(AcceptsSupportedFormatsAndReturnsPrivateSquare))]
    [InlineData(SKEncodedImageFormat.Jpeg, Jpeg)]
    [InlineData(SKEncodedImageFormat.Png, Png)]
    [InlineData(SKEncodedImageFormat.Webp, Webp)]
    public async Task AcceptsSupportedFormatsAndReturnsPrivateSquare(SKEncodedImageFormat format, string contentType)
    {
        var token = await CreateSessionAsync();
        var bytes = PhotoTestDataGenerator.Image(format, 1200, 1400);
        var photo = await SaveAsync(token, bytes, contentType, size: 1200);
        new Uri(ReadUrl(photo)).AbsolutePath.Should().Contain("/creators/photos/");

        using var decoded = SKBitmap.Decode(await minio.Http.GetByteArrayAsync(ReadUrl(photo), Cancellation));
        decoded.Width.Should().Be(1080);
        decoded.Height.Should().Be(1080);
        using var unsigned = await minio.Http.GetAsync(new Uri(ReadUrl(photo)).GetLeftPart(UriPartial.Path), Cancellation);
        unsigned.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var response = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        var current = await ReadAsync(response);
        current.GetProperty("missing").EnumerateArray().Should().NotContain(item => item.GetString() == "photo");
        var expiration = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(ReadUrl(current)).Query)
            ["X-Amz-Expires"].ToString();
        int.Parse(expiration, System.Globalization.CultureInfo.InvariantCulture).Should().BeInRange(3540, 3600);
    }

    [Theory(DisplayName = nameof(RejectsUnsupportedDeclaration))]
    [InlineData("image/gif", 90, "CREATORS_PHOTO_FORMAT_NOT_SUPPORTED")]
    [InlineData(Jpeg, 5_242_881, "CREATORS_PHOTO_TOO_LARGE")]
    public async Task RejectsUnsupportedDeclaration(string type, int size, string code)
    {
        var token = await CreateSessionAsync();
        using var response = await SendAsync(HttpMethod.Post, UploadPath, token, Declaration(type, size));
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, code);
    }

    [Fact(DisplayName = nameof(RejectsEleventhAuthorizationPerAccount))]
    public async Task RejectsEleventhAuthorizationPerAccount()
    {
        var token = await CreateSessionAsync();
        var other = await CreateSessionAsync();
        for (var index = 0; index < 10; index++)
        {
            await AuthorizeAsync(token, Jpeg, 25);
        }

        using var response = await SendAsync(HttpMethod.Post, UploadPath, token, Declaration(Jpeg, 25));
        await AssertProblemAsync(response, HttpStatusCode.TooManyRequests, "CREATORS_TOO_MANY_REQUESTS");
        response.Headers.RetryAfter.Should().NotBeNull();
        response.Headers.RetryAfter!.Delta.Should().BeGreaterThan(TimeSpan.Zero);
        await AuthorizeAsync(other, Jpeg, 25);
    }

    [Theory(DisplayName = nameof(RejectsInvalidBytesAndPreservesPhoto))]
    [InlineData("text", "CREATORS_PHOTO_FORMAT_NOT_SUPPORTED")]
    [InlineData("small", "CREATORS_PHOTO_TOO_SMALL")]
    [InlineData("oversized", "CREATORS_PHOTO_TOO_LARGE")]
    [InlineData("pixel-bomb", "CREATORS_PHOTO_TOO_LARGE")]
    [InlineData("crop", "CREATORS_PHOTO_CROP_INVALID")]
    public async Task RejectsInvalidBytesAndPreservesPhoto(string scenario, string code)
    {
        var token = await CreateSessionAsync();
        var initial = await SaveAsync(token, PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg), Jpeg);
        var contentType = scenario == "pixel-bomb" ? Png : Jpeg;
        var bytes = scenario switch
        {
            "text" => "not an image"u8.ToArray(),
            "small" => PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg, 399, 400),
            "pixel-bomb" => PhotoTestDataGenerator.SolidPng(8000, 7000),
            _ => PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg)
        };
        var upload = await AuthorizeAsync(token, contentType, scenario == "oversized" ? bytes.Length - 1 : bytes.Length);
        if (scenario == "oversized")
        {
            using var rejectedPut = await BrowserPutAsync(upload, bytes, contentType);
            rejectedPut.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            // Isolate the API's validation from the storage signature.
            await _factory!.Services.GetRequiredService<S3ObjectStorage>()
                .WriteAsync($"uploads/{upload.Id:N}", contentType, bytes, Cancellation);
        }
        else
        {
            await PutAsync(upload, bytes, contentType);
        }

        using var rejected = await ApplyAsync(token, upload.Id, new PhotoCrop(scenario == "crop" ? 250 : 0, 0, 400));
        await AssertProblemAsync(rejected, HttpStatusCode.UnprocessableEntity, code);
        using var current = await SendAsync(HttpMethod.Get, ShowcasePath, token);
        new Uri(ReadUrl(await ReadAsync(current))).AbsolutePath.Should().Be(new Uri(ReadUrl(initial)).AbsolutePath);
        using var stillReadable = await minio.Http.GetAsync(ReadUrl(initial), Cancellation);
        stillReadable.StatusCode.Should().Be(HttpStatusCode.OK);
        if (scenario != "crop")
        {
            await IsUnavailableAsync(token, upload.Id);
        }
    }

    [Theory(DisplayName = nameof(RejectsNegativeOrZeroCropWithBadRequest))]
    [InlineData(-1, 0, 400)]
    [InlineData(0, -1, 400)]
    [InlineData(0, 0, 0)]
    [InlineData(0, 0, -400)]
    public async Task RejectsNegativeOrZeroCropWithBadRequest(int x, int y, int size)
    {
        var token = await CreateSessionAsync();
        using var response = await ApplyAsync(token, Guid.CreateVersion7(), new PhotoCrop(x, y, size));
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "CREATORS_VALIDATION_ERROR");
    }

    [Theory(DisplayName = nameof(RejectsCropBelowMinimumSideBeforeReadingStorage))]
    [InlineData(1)]
    [InlineData(399)]
    public async Task RejectsCropBelowMinimumSideBeforeReadingStorage(int size)
    {
        var token = await CreateSessionAsync();
        var upload = await AuthorizeAsync(token, Jpeg, 25);
        using var response = await ApplyAsync(token, upload.Id, new PhotoCrop(0, 0, size));
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_CROP_INVALID");
    }

    [Fact(DisplayName = nameof(RejectsEleventhApplicationPerAccount))]
    public async Task RejectsEleventhApplicationPerAccount()
    {
        var token = await CreateSessionAsync();
        var other = await CreateSessionAsync();
        for (var index = 0; index < 10; index++)
        {
            await IsUnavailableAsync(token, Guid.CreateVersion7());
        }

        using var limited = await ApplyAsync(token, Guid.CreateVersion7());
        await AssertProblemAsync(limited, HttpStatusCode.TooManyRequests, "CREATORS_TOO_MANY_REQUESTS");
        limited.Headers.RetryAfter.Should().NotBeNull();
        limited.Headers.RetryAfter!.Delta.Should().BeGreaterThan(TimeSpan.Zero);
        await IsUnavailableAsync(other, Guid.CreateVersion7());
        await AuthorizeAsync(token, Jpeg, 25);
    }

    [Fact(DisplayName = nameof(ReturnsNoStoreCacheControlOnEveryShowcaseResponse))]
    public async Task ReturnsNoStoreCacheControlOnEveryShowcaseResponse()
    {
        const string email = "photo-cache-control@example.test";
        var token = await CreateSessionAsync(start: false, email: email);
        await Fixture.DispatchAsync(Cancellation);
        var confirmationEmail = Fixture.Mailbox.Messages.Single(message => message.Recipient == email);
        var confirmationToken = Microsoft.AspNetCore.WebUtilities.QueryHelpers
            .ParseQuery(new Uri(confirmationEmail.Text.Split('\n')[^1]).Query)["token"].ToString();
        using var confirmed = await Fixture.Client.PostAsJsonAsync(
            "/api/v1/accounts/email-confirmations", new { token = confirmationToken }, Cancellation);
        confirmed.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await AssertNoStoreAsync(HttpMethod.Post, ShowcasePath, token, HttpStatusCode.Created);
        await AssertNoStoreAsync(HttpMethod.Get, ShowcasePath, token, HttpStatusCode.OK);
        await AssertNoStoreAsync(HttpMethod.Put, ShowcasePath + "/profile", token, HttpStatusCode.OK,
            JsonContent.Create(new { publicName = "Vitrine privada", bio = "Mostro o comércio e os passeios da cidade." }));
        var bytes = PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg);
        var upload = await AuthorizeAsync(token, Jpeg, bytes.Length);
        await PutAsync(upload, bytes, Jpeg);
        await AssertNoStoreAsync(HttpMethod.Put, PhotoPath, token, HttpStatusCode.OK,
            Application(upload.Id, new PhotoCrop(0, 0, 400)));
        await AssertNoStoreAsync(HttpMethod.Put, ShowcasePath + "/networks", token, HttpStatusCode.OK,
            JsonContent.Create(new { networks = new[] { new { network = "instagram", handle = "vitrineprivada", declaredFollowers = 5000 } } }));
        await AssertNoStoreAsync(HttpMethod.Put, ShowcasePath + "/positioning", token, HttpStatusCode.OK,
            JsonContent.Create(new { municipalityCode = "3304557", nicheIds = new[] { "food" }, mainNicheId = "food" }));
        await AssertNoStoreAsync(HttpMethod.Put, ShowcasePath + "/media-kit", token, HttpStatusCode.OK,
            JsonContent.Create(new { works = Array.Empty<object>(), audience = (object?)null }));
        using var package = await SendAsync(HttpMethod.Post, ShowcasePath + "/packages", token,
            JsonContent.Create(new { title = "Vídeo local", network = "instagram", description = "Vídeo editado.", priceInCents = 25000 }));
        package.StatusCode.Should().Be(HttpStatusCode.Created);
        await AssertNoStoreAsync(HttpMethod.Post, ShowcasePath + "/publish", token, HttpStatusCode.OK);
        await AssertNoStoreAsync(HttpMethod.Post, ShowcasePath + "/pause", token, HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(UsesOrientedCoordinatesAndStripsExifAndXmp))]
    public async Task UsesOrientedCoordinatesAndStripsExifAndXmp()
    {
        var token = await CreateSessionAsync();
        var original = PhotoTestDataGenerator.OrientedJpeg();
        using var data = SKData.CreateCopy(original);
        using var codec = SKCodec.Create(data);
        codec.EncodedOrigin.Should().Be(SKEncodedOrigin.RightTop);

        var result = await SaveAsync(token, original, Jpeg, y: 400);
        var bytes = await minio.Http.GetByteArrayAsync(ReadUrl(result), Cancellation);
        using var decoded = SKBitmap.Decode(bytes);
        decoded.GetPixel(200, 200).Blue.Should().BeGreaterThan(200);
        decoded.GetPixel(200, 200).Red.Should().BeLessThan(50);
        Contains(bytes, "EXIF"u8).Should().BeFalse();
        Contains(bytes, "XMP "u8).Should().BeFalse();
    }

    [Fact(DisplayName = nameof(RejectsForeignExpiredAndUsedUploads))]
    public async Task RejectsForeignExpiredAndUsedUploads()
    {
        var owner = await CreateSessionAsync();
        var other = await CreateSessionAsync();
        var bytes = PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg);
        var upload = await AuthorizeAsync(owner, Jpeg, bytes.Length);
        await PutAsync(upload, bytes, Jpeg);
        await IsUnavailableAsync(other, upload.Id);
        using var applied = await ApplyAsync(owner, upload.Id);
        applied.StatusCode.Should().Be(HttpStatusCode.OK);
        await IsUnavailableAsync(owner, upload.Id);

        var expiring = await AuthorizeAsync(owner, Jpeg, bytes.Length);
        await PutAsync(expiring, bytes, Jpeg);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(10));
        await IsUnavailableAsync(owner, expiring.Id);
    }

    [Fact(DisplayName = nameof(OnlyOneConcurrentApplyWins))]
    public async Task OnlyOneConcurrentApplyWins()
    {
        var token = await CreateSessionAsync();
        var bytes = PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg);
        var upload = await AuthorizeAsync(token, Jpeg, bytes.Length);
        await PutAsync(upload, bytes, Jpeg);
        using var first = await StartPausedProcessorAsync(token, upload.Id);
        var secondTask = ApplyAsync(token, upload.Id);
        _pause!.Release.TrySetResult();

        using var firstResponse = await first.Response.WaitAsync(Deadline, Cancellation);
        using var secondResponse = await secondTask.WaitAsync(Deadline, Cancellation);
        new[] { firstResponse.StatusCode, secondResponse.StatusCode }.Should().BeEquivalentTo(
            [HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity]);
        var loser = firstResponse.IsSuccessStatusCode ? secondResponse : firstResponse;
        await AssertProblemAsync(loser, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE");
    }

    [Fact(DisplayName = nameof(ProfileCanSaveWhilePhotoProcessingIsPaused))]
    public async Task ProfileCanSaveWhilePhotoProcessingIsPaused()
    {
        var token = await CreateSessionAsync();
        var bytes = PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg);
        var upload = await AuthorizeAsync(token, Jpeg, bytes.Length);
        await PutAsync(upload, bytes, Jpeg);
        using var pending = await StartPausedProcessorAsync(token, upload.Id);
        try
        {
            using var profile = await SendAsync(HttpMethod.Put, ShowcasePath + "/profile", token,
                JsonContent.Create(new { publicName = "Um nome público", bio = "Uma bio de teste com mais de vinte caracteres." }))
                .WaitAsync(Deadline, Cancellation);
            profile.StatusCode.Should().Be(HttpStatusCode.OK);
        }
        finally
        {
            _pause!.Release.TrySetResult();
        }

        using var applied = await pending.Response.WaitAsync(Deadline, Cancellation);
        applied.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadAsync(applied)).GetProperty("publicName").GetString().Should().Be("Um nome público");
    }

    [Fact(DisplayName = nameof(WorkerDeletesReplacedAndAbandonedPhotosButKeepsCurrent))]
    public async Task WorkerDeletesReplacedAndAbandonedPhotosButKeepsCurrent()
    {
        var token = await CreateSessionAsync();
        var bytes = PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg);
        var oldPhoto = await SaveAsync(token, bytes, Jpeg);
        var newPhoto = await SaveAsync(token, bytes, Jpeg);
        var abandoned = await AuthorizeAsync(token, Jpeg, bytes.Length);
        await PutAsync(abandoned, bytes, Jpeg);

        await using var scope = _factory!.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CreatorsDbContext>();
        var attempt = PhotoAttempt.Create(abandoned.Id);
        db.Add(attempt);
        await db.SaveChangesAsync(Cancellation);
        var storage = scope.ServiceProvider.GetRequiredService<IShowcasePhotoStorage>();
        await storage.WriteAsync(attempt.Key, bytes, Cancellation);
        var dispatcher = scope.ServiceProvider.GetServices<IModuleOutboxProcessor>()
            .Single(processor => processor.ModuleName == CreatorsDbContext.SchemaName);
        (await dispatcher.ProcessBatchAsync(Cancellation)).Should().Be(2);

        var cleanup = scope.ServiceProvider.GetRequiredService<PhotoCleanup>();
        await cleanup.DeleteReplacedAsync(Cancellation);
        using var old = await minio.Http.GetAsync(ReadUrl(oldPhoto), Cancellation);
        old.StatusCode.Should().Be(HttpStatusCode.NotFound);

        Fixture.Clock.Advance(TimeSpan.FromDays(2));
        await cleanup.DeleteExpiredAsync(Fixture.Clock.GetUtcNow().AddDays(-1), Cancellation);
        (await storage.ReadAsync(attempt.Key, bytes.Length, Cancellation)).Should().BeNull();
        (await storage.ReadAsync($"uploads/{abandoned.Id:N}", bytes.Length, Cancellation)).Should().BeNull();
        (await db.Set<PhotoUpload>().AnyAsync(item => item.Id == abandoned.Id, Cancellation)).Should().BeFalse();
        using var current = await minio.Http.GetAsync(ReadUrl(newPhoto), Cancellation);
        current.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = nameof(DoesNotLogSignedUrls))]
    public async Task DoesNotLogSignedUrls()
    {
        var telemetry = Fixture.ProfileTelemetry;
        telemetry.Logs.Clear();
        telemetry.Spans.Clear();
        telemetry.Enabled = true;
        try
        {
            var token = await CreateSessionAsync();
            var photo = await SaveAsync(token, PhotoTestDataGenerator.Image(SKEncodedImageFormat.Jpeg), Jpeg);
            ReadUrl(photo).Should().Contain("X-Amz-Signature");
            telemetry.Logs.Should().NotBeEmpty();
            var logAndTags = telemetry.Logs.Concat(telemetry.Spans.SelectMany(span =>
                span.TagObjects.Select(tag => tag.Value?.ToString() ?? "")));
            logAndTags.Should().NotContain(item => item.Contains("X-Amz-Signature", StringComparison.OrdinalIgnoreCase)
                || item.Contains("X-Amz-Credential", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            telemetry.Enabled = false;
        }
    }

    private async Task<PausedApplication> StartPausedProcessorAsync(string token, Guid uploadId)
    {
        _processor = new ShowcasePhotoProcessor();
        _pause = new PhotoProcessingPause(_processor);
        var factory = _factory!.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IShowcasePhotoProcessor>(_pause))));
        var client = factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Put, PhotoPath)
        {
            Content = Application(uploadId, new PhotoCrop(0, 0, 400))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var call = new PausedApplication(client, request, client.SendAsync(request, Cancellation));
        try
        {
            await _pause.Entered.Task.WaitAsync(Deadline, Cancellation);
            return call;
        }
        catch
        {
            _pause.Release.TrySetResult();
            call.Dispose();
            throw;
        }
    }

    private async Task<JsonElement> SaveAsync(string token, byte[] bytes, string contentType, int size = 400, int y = 0)
    {
        var upload = await AuthorizeAsync(token, contentType, bytes.Length);
        await PutAsync(upload, bytes, contentType);
        using var applied = await ApplyAsync(token, upload.Id, new PhotoCrop(0, y, size));
        applied.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadAsync(applied);
    }

    private async Task<Upload> AuthorizeAsync(string token, string contentType, int length)
    {
        using var authorization = await SendAsync(HttpMethod.Post, UploadPath, token, Declaration(contentType, length));
        authorization.StatusCode.Should().Be(HttpStatusCode.Created);
        authorization.Headers.Location.Should().NotBeNull();
        authorization.Headers.Location!.ToString().Should().EndWith(PhotoPath);
        AssertNoStoreHeader(authorization);
        var json = await ReadAsync(authorization);
        json.GetProperty("headers").GetProperty("Content-Type").GetString().Should().Be(contentType);
        json.GetProperty("expiresAt").GetDateTimeOffset().Should()
            .BeCloseTo(Fixture.Clock.GetUtcNow().AddMinutes(10), TimeSpan.FromSeconds(1));
        return new Upload(json.GetProperty("uploadId").GetGuid(), new Uri(json.GetProperty("uploadUrl").GetString()!));
    }

    private async Task PutAsync(Upload upload, byte[] bytes, string type)
    {
        using var response = await BrowserPutAsync(upload, bytes, type);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<HttpResponseMessage> BrowserPutAsync(Upload upload, byte[] bytes, string type)
    {
        using var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(type);
        return await minio.Http.PutAsync(upload.Url, content, Cancellation);
    }

    private Task<HttpResponseMessage> ApplyAsync(string token, Guid uploadId, PhotoCrop? crop = null)
        => SendAsync(HttpMethod.Put, PhotoPath, token, Application(uploadId, crop ?? new(0, 0, 400)));

    private async Task IsUnavailableAsync(string token, Guid uploadId)
    {
        using var response = await ApplyAsync(token, uploadId);
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "CREATORS_PHOTO_UPLOAD_NOT_AVAILABLE");
    }

    private async Task AssertNoStoreAsync(
        HttpMethod method, string path, string token, HttpStatusCode expected, HttpContent? content = null)
    {
        using var response = await SendAsync(method, path, token, content);
        response.StatusCode.Should().Be(expected);
        AssertNoStoreHeader(response);
    }

    private static void AssertNoStoreHeader(HttpResponseMessage response)
    {
        response.Headers.CacheControl.Should().NotBeNull();
        response.Headers.CacheControl!.Private.Should().BeTrue();
        response.Headers.CacheControl.NoStore.Should().BeTrue();
    }

    private static string ReadUrl(JsonElement showcase) => showcase.GetProperty("photo").GetProperty("url").GetString()!;
    private static JsonContent Declaration(string contentType, int sizeInBytes) => JsonContent.Create(new { contentType, sizeInBytes });
    private static JsonContent Application(Guid uploadId, PhotoCrop crop) => JsonContent.Create(new { uploadId, crop });
    private static bool Contains(byte[] bytes, ReadOnlySpan<byte> marker) => bytes.AsSpan().IndexOf(marker) >= 0;

    private sealed record Upload(Guid Id, Uri Url);

    private sealed record PausedApplication(
        HttpClient Client, HttpRequestMessage Request, Task<HttpResponseMessage> Response) : IDisposable
    {
        public void Dispose()
        {
            Request.Dispose();
            Client.Dispose();
        }
    }
}
