using System.Net;
using AwesomeAssertions;
using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Infra.Photos;
using InflueConnect.Tests.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace InflueConnect.IntegrationTests.Worker;

public sealed class ApiStorageStartupTest
{
    [Fact(DisplayName = nameof(ApiResolvesTheProductionPhotoAdapters))]
    [Trait("Integration", "Api - Startup")]
    public async Task ApiResolvesTheProductionPhotoAdapters()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        factory.Services.GetRequiredService<IShowcasePhotoStorage>().Should().BeOfType<ShowcasePhotoStorage>();
        factory.Services.GetRequiredService<IShowcasePhotoProcessor>().Should().BeOfType<ShowcasePhotoProcessor>();
    }

    [Fact(DisplayName = nameof(ApiRejectsMissingStorageCredentials))]
    [Trait("Integration", "Api - Startup")]
    public async Task ApiRejectsMissingStorageCredentials()
    {
        using var recorder = new StartupFailureRecorder();
        await using var factory = CreateFactory().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Storage:SecretKey", "");
            builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(recorder));
        });

        Action start = () => factory.CreateClient();
        start.Should().Throw<Exception>();
        recorder.Failures.OfType<OptionsValidationException>().Should()
            .Contain(failure => failure.Message.Contains("Storage:SecretKey", StringComparison.Ordinal));
    }

    private static WebApplicationFactory<Program> CreateFactory()
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseTestStorage();
            builder.UseSetting("ConnectionStrings:DefaultConnection",
                "Host=127.0.0.1;Database=api_storage_test;Username=test;Password=test");
            builder.UseSetting("Auth:Jwt:SigningKey", "test-only-signing-key-for-api-storage-test");
        });
}
